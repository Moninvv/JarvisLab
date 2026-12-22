using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Threading;
using UnityEngine;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using UnityEngine.Windows.Speech;
#endif

/// Voz de Jarvis y dictado por micrófono. Windows sintetiza la frase (preferimos una voz masculina en español),
/// y aquí se le da un tono más grave y un leve eco metálico de asistente.
public class Voz : MonoBehaviour
{
    public bool Activa;   // apagada hasta que se active en Ajustes
    public bool Escuchando { get; private set; }
    public bool Hablando => fuente && fuente.isPlaying;
    public float Duracion { get; private set; }
    public float Pico { get; private set; }
    public string Nombre { get; private set; } = "";
    public event Action<string> AlOir;
    public event Action<string> AlFallar;
    Process proceso;
    AudioSource fuente;
    int turno;
    readonly ConcurrentQueue<string> llegadas = new ConcurrentQueue<string>();

    // Protocolo por líneas: entra "turno base64(texto)" y sale "turno voz_en_base64 wav_en_base64".
    const string Guion = @"
$ErrorActionPreference = 'Stop'
try {
  Add-Type -AssemblyName System.Runtime.WindowsRuntime
  [void][Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType = WindowsRuntime]
  $s = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
  $es = @([Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | Where-Object { $_.Language -like 'es*' } | Sort-Object { $_.Gender -ne 'Male' })
  if (-not $es) { throw 'sin voz' }
  $s.Voice = $es[0]; $nombre = $es[0].DisplayName
  $s.Options.AudioPitch = 0.88; $s.Options.SpeakingRate = 1.08
  $tarea = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1
  $tarea = $tarea.MakeGenericMethod([Windows.Media.SpeechSynthesis.SpeechSynthesisStream])
  $hacer = { param($x) $r = $tarea.Invoke($null, @($s.SynthesizeTextToStreamAsync($x))).Result; $m = New-Object IO.MemoryStream; [IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($r).CopyTo($m); ,$m.ToArray() }
  [void](& $hacer 'a')
} catch {
  Add-Type -AssemblyName System.Speech
  $v = New-Object System.Speech.Synthesis.SpeechSynthesizer
  $es = $v.GetInstalledVoices() | Where-Object { $_.VoiceInfo.Culture.TwoLetterISOLanguageName -eq 'es' } | Select-Object -First 1
  if ($es) { $v.SelectVoice($es.VoiceInfo.Name) }
  $nombre = $v.Voice.Name
  $hacer = { param($x) $m = New-Object IO.MemoryStream; $v.SetOutputToWaveStream($m); $v.Speak($x); $v.SetOutputToNull(); ,$m.ToArray() }
}
$n = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($nombre))
while ($null -ne ($l = [Console]::In.ReadLine())) {
  try {
    $p = $l.Split(' ')
    $w = & $hacer ([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($p[1])))
    [Console]::Out.WriteLine($p[0] + ' ' + $n + ' ' + [Convert]::ToBase64String($w)); [Console]::Out.Flush()
  } catch { }
}";

    void Awake()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0;
    }

    public void Decir(string texto)
    {
        if (!Activa || string.IsNullOrWhiteSpace(texto)) return;
        Callar();
        if (texto.Length > 600) texto = texto.Substring(0, 600);
        texto = texto.Replace("*", "").Replace("`", "").Replace("«", "").Replace("»", "");
        try
        {
            if (proceso != null && !proceso.HasExited && vozInglesa != Idioma.Ingles) { proceso.StandardInput.Close(); proceso = null; }   // termina solo
            if (proceso == null || proceso.HasExited) Arrancar();
            proceso.StandardInput.WriteLine(turno + " " + Convert.ToBase64String(Encoding.UTF8.GetBytes(texto)));
            proceso.StandardInput.Flush();
        }
        catch (Exception e) { UnityEngine.Debug.LogWarning("Voz no disponible: " + e.Message); Activa = false; }
    }

    /// Corta lo que suena y descarta lo que aún se esté sintetizando.
    public void Callar() { turno++; if (fuente) fuente.Stop(); }

    bool vozInglesa;
    void Arrancar()
    {
        vozInglesa = Idioma.Ingles;
        var guion = !vozInglesa ? Guion : Guion.Replace("-like 'es*'", "-like 'en*'").Replace("-eq 'es'", "-eq 'en'").Replace("{ $_.Gender -ne 'Male' }", "{ $_.Gender -ne 'Male' }, { $_.Language -ne 'en-GB' }");
        proceso = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(guion)))
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true });
        var salida = proceso.StandardOutput;
        new Thread(() =>
        {
            try { string l; while ((l = salida.ReadLine()) != null) llegadas.Enqueue(l); }
            catch (Exception) { }   // el proceso se cerró
        }) { IsBackground = true }.Start();
    }

    void Update()
    {
        while (llegadas.TryDequeue(out var l))
        {
            var p = l.Split(' ');
            if (p.Length != 3 || p[0] != turno.ToString() || !Activa) continue;
            try
            {
                Nombre = Encoding.UTF8.GetString(Convert.FromBase64String(p[1]));
                Reproducir(Convert.FromBase64String(p[2]));
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("Audio de voz no válido: " + e.Message); }
        }
    }

    void Reproducir(byte[] w)
    {
        int canales = 1, hz = 22050, ini = 0, largo = 0;
        for (int i = 12; i + 8 <= w.Length;)
        {
            string id = Encoding.ASCII.GetString(w, i, 4); int n = BitConverter.ToInt32(w, i + 4);
            if (id == "fmt ")
            {
                canales = BitConverter.ToInt16(w, i + 10); hz = BitConverter.ToInt32(w, i + 12);
                if (BitConverter.ToInt16(w, i + 22) != 16) throw new Exception("se esperaba PCM de 16 bits");
            }
            if (id == "data") { ini = i + 8; largo = n < 0 ? w.Length - ini : Mathf.Min(n, w.Length - ini); break; }
            i += 8 + n + (n & 1);
        }
        int total = largo / 2 / canales;
        if (total == 0) throw new Exception("vacío");
        var x = new float[total + hz / 2];          // medio segundo extra para la cola del eco
        for (int i = 0; i < total; i++) x[i] = BitConverter.ToInt16(w, ini + i * 2 * canales) / 32768f;
        fuente.clip = AudioClip.Create("voz", x.Length, 1, hz, false);
        fuente.clip.SetData(Efecto(x, hz), 0);
        Duracion = fuente.clip.length;
        fuente.Play();
    }

    /// Dos reflejos muy cortos dan el timbre metálico; dos ecos tenues, la sensación de sala.
    float[] Efecto(float[] x, int hz)
    {
        int a = hz * 7 / 1000, b = hz * 13 / 1000, c = hz * 61 / 1000, d = hz * 97 / 1000;
        var y = new float[x.Length];
        float grave = 0, pico = .001f, k = 1 - Mathf.Exp(-2 * Mathf.PI * 260 / hz);
        for (int i = 0; i < x.Length; i++)
        {
            grave += k * (x[i] - grave);            // refuerzo de graves
            float v = x[i] + grave * .5f;
            if (i >= a) v += .22f * x[i - a];
            if (i >= b) v -= .16f * x[i - b];
            if (i >= c) v += .10f * y[i - c];
            if (i >= d) v += .08f * y[i - d];
            y[i] = v; pico = Mathf.Max(pico, Mathf.Abs(v));
        }
        for (int i = 0; i < y.Length; i++) y[i] *= .85f / pico;
        Pico = .85f;
        return y;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    DictationRecognizer dictado;

    public void Alternar()
    {
        if (Escuchando) { Parar(); return; }
        Callar();
        try
        {
            dictado = new DictationRecognizer();
            dictado.DictationResult += (t, _) => { Parar(); AlOir?.Invoke(t); };
            dictado.DictationError += (e, _) => { Parar(); AlFallar?.Invoke(e); };
            dictado.DictationComplete += _ => Escuchando = false;
            dictado.Start();
            Escuchando = true;
        }
        catch (Exception e) { Parar(); AlFallar?.Invoke(e.Message); }
    }

    void Parar()
    {
        Escuchando = false;
        if (dictado == null) return;
        if (dictado.Status == SpeechSystemStatus.Running) dictado.Stop();
        dictado.Dispose(); dictado = null;
    }
#else
    public void Alternar() => AlFallar?.Invoke(Idioma.L("El dictado solo funciona en Windows.", "Dictation only works on Windows."));
    void Parar() { }
#endif

    void OnDestroy()
    {
        Parar();
        // Al cerrar su entrada, el proceso de voz termina solo.
        try { proceso?.StandardInput.Close(); } catch { }
    }
}
