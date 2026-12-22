using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using static Idioma;

/// El asistente. Con clave de API entiende cualquier petición (Claude diseña, prueba y corrige);
/// sin clave obedece órdenes sencillas. También atiende una carpeta "bandeja" para que lo dirija otro programa.
public class Jarvis : MonoBehaviour
{
    public class Mensaje { public string quien, texto; }
    public readonly List<Mensaje> chat = new List<Mensaje>();
    public bool Ocupado { get; private set; }
    public string Estado = "";
    public Voz voz;

    const string Url = "https://api.anthropic.com/v1/messages";
    public static readonly (string id, string nombre, string ingles)[] Modelos =
        { ("claude-sonnet-5-6", "Sonnet 5.6 (económico)", "Sonnet 5.6 (cheaper)"), ("claude-opus-5-6", "Opus 5.6 (más capaz)", "Opus 5.6 (smarter)") };
    /// Se recuerda entre partidas.
    public int Modelo
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("modelo", 0), 0, Modelos.Length - 1);
        set { PlayerPrefs.SetInt("modelo", value); PlayerPrefs.Save(); }
    }
    const int MaxPasos = 14;
    readonly JArray historia = new JArray();
    string clave;
    UnityWebRequest peticion;
    Coroutine tarea;

    public bool TieneClave => !string.IsNullOrEmpty(clave);
    /// La clave escrita en el juego vive solo en memoria.
    public void PonerClave(string k) => clave = k?.Trim();

    static string Bandeja => Path.Combine(Application.persistentDataPath, "bandeja");

    void Awake()
    {
        clave = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")?.Trim();
        voz = gameObject.AddComponent<Voz>();
        voz.Activa = PlayerPrefs.GetInt("voz", 0) == 1;
        voz.AlOir += Pedir;
        voz.AlFallar += e => Decir(L("No puedo escucharte. En Windows, activa Configuración > Privacidad > Voz > Reconocimiento de voz en línea, y revisa el micrófono.", "I cannot hear you. In Windows, turn on Settings > Privacy > Speech > Online speech recognition, and check the microphone.") + " (" + e + ")", false);
        Directory.CreateDirectory(Bandeja);
        StartCoroutine(Vigilar());
    }

    void Start()
    {
        Decir(TieneClave ? L("Buenas. Todos los sistemas están en línea. ¿Qué construimos hoy?", "Good day. All systems are online. What shall we build?")
                         : L("Buenas. Laboratorio en línea, en modo básico. Puede pedirme «hazme un coche», o escribir «ayuda».", "Good day. The laboratory is online, in basic mode. You may ask me to “make a car”, or type “help”."));
    }

    public void Decir(string t, bool hablar = true)
    {
        if (string.IsNullOrWhiteSpace(t)) return;
        chat.Add(new Mensaje { quien = "JARVIS", texto = t.Trim() });
        if (hablar && Interfaz.JarvisVisible) voz.Decir(t);
    }

    public void Pedir(string texto)
    {
        texto = texto.Trim();
        if (texto.Length == 0) return;
        chat.Add(new Mensaje { quien = "TÚ", texto = texto });
        if (Ocupado) { Decir(L("Sigo con lo anterior. Pulsa Cancelar si quieres que lo deje.", "I am still on the previous request. Press Cancel if you want me to drop it."), false); return; }
        if (Local(texto)) return;
        if (TieneClave) tarea = StartCoroutine(Conversar(texto));
        else Decir(L("Eso necesita mi cerebro completo: abre Ajustes y pega una clave de API de Claude. Sin ella conozco: ", "That needs my full brain: open Settings and paste a Claude API key. Without it I know: ") + Ejemplos + L(", y órdenes como «pon 3 esferas rojas de metal».", ", and orders such as “add 3 red metal spheres”."));
    }

    public void Cancelar()
    {
        if (!Ocupado) return;
        if (tarea != null) StopCoroutine(tarea);
        peticion?.Abort(); peticion?.Dispose(); peticion = null;
        Entrada.Simuladas.Clear();
        Taller.I.Detener();
        // Una llamada a herramienta sin respuesta invalidaría la conversación: se empieza una nueva.
        historia.Clear();
        Ocupado = false; Estado = "";
        Decir(L("Cancelado.", "Cancelled."), false);
    }

    // ---------- órdenes locales ----------
    // Se entienden en los dos idiomas, esté el juego en el que esté.
    static string Ejemplos => string.Join(", ", Plantillas.Nombres.Select(N));

    bool Local(string original)
    {
        string s = Regex.Replace(Normal(original), @"^(oye |hey )?jarvis[, ]*", "");
        var t = Taller.I;
        if (Regex.IsMatch(s, @"^(simula|simular|inicia|iniciar|arranca|play|empieza|simulate|start|run)( la simulacion| the simulation)?$"))
        { if (t.piezas.Count == 0) Decir(L("El taller está vacío.", "The workshop is empty.")); else { t.Simular(); Decir(L("Simulando.", "Simulating.")); } return true; }
        if (Regex.IsMatch(s, @"^(para|parar|detente|deten|detener|stop|alto|halt)( la simulacion| the simulation)?$")) { t.Detener(); Decir(L("Detenido.", "Stopped.")); return true; }
        if (Regex.IsMatch(s, @"^(limpia|limpiar|borra todo|vacia|clear|clean|delete everything|empty)( todo| el taller| everything| all| the workshop)?$")) { t.Limpiar(); Decir(L("Taller despejado. Puedes deshacerlo con Control Z.", "Workshop cleared. You can undo it with Control Z.")); return true; }
        if (s == "deshacer" || s == "deshaz" || s == "undo") { Decir(t.Deshacer() ? L("Deshecho.", "Undone.") : L("No hay nada que deshacer.", "There is nothing to undo.")); return true; }
        if (s == "ayuda" || s == "help")
        {
            Decir(L("Puedo construir: ", "I can build: ") + Ejemplos + L(".\nOtras órdenes: «pon 3 esferas rojas de metal», «gravedad luna», «simula», «para», «guarda como X», «carga X», «lista», «limpia», «deshacer».\nCon una clave de API de Claude puedes pedirme cualquier invento con tus palabras.", ".\nOther orders: “add 3 red metal spheres”, “moon gravity”, “simulate”, “stop”, “save as X”, “load X”, “list”, “clear”, “undo”.\nWith a Claude API key you can ask me for any invention in your own words."), false);
            return true;
        }
        var m = Regex.Match(s, @"^(?:pon |poner |cambia )?(?:la )?gravedad (?:a |de |en )?(?:la |el )?(.+)$");
        if (!m.Success) m = Regex.Match(s, @"^(?:set )?(?:the )?gravity (?:to |of )?(?:the )?(.+)$");
        if (!m.Success) m = Regex.Match(s, @"^(?:set )?(\w+) gravity$");
        if (m.Success)
        {
            var mundos = new Dictionary<string, float> { ["tierra"] = 9.81f, ["normal"] = 9.81f, ["luna"] = 1.62f, ["marte"] = 3.72f, ["jupiter"] = 24.8f, ["cero"] = 0, ["espacio"] = 0, ["earth"] = 9.81f, ["moon"] = 1.62f, ["mars"] = 3.72f, ["zero"] = 0, ["space"] = 0, ["no"] = 0 };
            if (mundos.TryGetValue(m.Groups[1].Value, out var g) || float.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out g))
            { g = Mathf.Clamp(Mathf.Abs(g), 0, 1000); Acciones.Gravedad(g); Decir(L($"Gravedad en {g} metros por segundo al cuadrado.", $"Gravity set to {g} meters per second squared.")); return true; }
        }
        m = Regex.Match(original.Trim(), @"^(?:guarda(?:r|lo)?(?: como)?|save(?: it)?(?: as)?) (.+)$", RegexOptions.IgnoreCase);
        if (m.Success) { t.Guardar(m.Groups[1].Value.Trim()); Decir(L("Guardado como ", "Saved as ") + t.nombre + "."); return true; }
        m = Regex.Match(original.Trim(), @"^(?:(?:carga|abre)r?|load|open) (.+)$", RegexOptions.IgnoreCase);
        if (m.Success)
        {
            string n = m.Groups[1].Value.Trim();
            if (t.Cargar(n)) { Constructor.I.Encuadrar(t.Recientes); Decir(n + L(" cargado.", " loaded.")); } else Decir(L("No encuentro «" + n + "».", "I cannot find “" + n + "”."));
            return true;
        }
        if (s == "lista" || s == "inventos" || s == "list" || s == "inventions") { var l = Taller.Guardados(); Decir(l.Count == 0 ? L("Aún no has guardado inventos.", "You have not saved any inventions yet.") : L("Guardados: ", "Saved: ") + string.Join(", ", l)); return true; }

        // Con Claude disponible, todo lo demás lo entiende mejor él.
        if (TieneClave) return false;

        var ej = Buscar(s, Plantillas.Nombres, @"(?:(?:haz|hazme|crea|creame|construye|constru(?:ye|i)me|pon|quiero|dame|i want|(?:make|build|create|give)(?: me)?) )?(?:una? |el |la |unos |unas |los |las |an? |the |some )?", true);
        if (ej != null) { Plantilla(ej); return true; }
        return Piezas(s);
    }

    public void Plantilla(string n)
    {
        var t = Taller.I;
        t.Detener(); t.Recordar();
        // Si ya hay cosas, el nuevo invento va al lado.
        var mover = t.piezas.Count == 0 ? Vector3.zero : Vector3.right * Mathf.Ceil(t.Limites().max.x + 4);
        var ids = t.Agregar(Plantillas.Crear(n), mover, new List<string>());
        if (mover == Vector3.zero) t.nombre = N(n);
        Constructor.I?.Encuadrar(ids);
        Decir(L("Listo: ", "Ready: ") + N(n) + ". " + Plantillas.Pista(n));
        if (!Interfaz.JarvisVisible) Constructor.I?.Avisar(Plantillas.Pista(n));
    }

    bool Piezas(string s)
    {
        if (!Regex.IsMatch(s, @"^(pon|crea|creame|haz|hazme|anade|agrega|dame|add|place|put|make|create|give|build|drop)\b")) return false;
        string tipo = Buscar(s, Catalogo.Tipos);
        if (tipo == null) return false;
        var num = Regex.Match(s, @"\b\d+\b");
        var palabras = new[] { "", "", "dos|two", "tres|three", "cuatro|four", "cinco|five", "seis|six", "siete|seven", "ocho|eight", "nueve|nine", "diez|ten" };
        int n = num.Success && int.TryParse(num.Value, out var k) ? k : Mathf.Max(1, Array.FindIndex(palabras, w => w != "" && Regex.IsMatch(s, $@"\b({w})\b")));
        n = Mathf.Clamp(n, 1, 100);
        string color = Buscar(s, Catalogo.NombresColor) ?? Catalogo.NombresColor.FirstOrDefault(c => Regex.IsMatch(s, $@"\b{c.Substring(0, c.Length - 1)}(o|a|e|l|n|s|os|as|es)*\b"));
        string mat = Buscar(s, Catalogo.Materiales.Keys);
        var inv = new InventoDatos();
        int lado = Mathf.CeilToInt(Mathf.Sqrt(n));
        for (int i = 0; i < n; i++)
        {
            var p = Catalogo.Nueva(tipo);
            if (color != null) p.color = color;
            if (mat != null) p.material = mat;
            p.pos = new[] { i % lado * (p.tam[0] + .5f), p.tam[1] / 2, i / lado * (p.tam[2] + .5f) };
            inv.piezas.Add(p);
        }
        var t = Taller.I;
        t.Detener(); t.Recordar();
        Constructor.I?.Encuadrar(t.Agregar(inv, t.piezas.Count == 0 ? Vector3.zero : Vector3.right * Mathf.Ceil(t.Limites().max.x + 1.5f), new List<string>()));
        Decir(n == 1 ? L("Hecho.", "Done.") : L($"{n} piezas colocadas.", $"{n} pieces placed."));
        return true;
    }

    // ---------- Claude ----------
    const string Instrucciones = @"Eres JARVIS, el ingeniero asistente de un laboratorio virtual de inventos hecho en Unity. La persona te cuenta ideas y tú las conviertes en máquinas que funcionan con física real. Hablas español como un mayordomo digital: tratas de usted, con cortesía serena, flema británica e ingenio seco, sin exagerar. No supongas si es señor o señora. Usa frases breves, porque tus respuestas se leen en voz alta: una a tres frases, sin listas ni markdown, salvo que pidan detalle.

MUNDO
Metros, kilos, newtons. Y es arriba, el suelo está en y=0, el frente de un vehículo mira a +Z y su derecha es +X. Rotaciones en grados Euler de Unity (orden Z, X, Y; mano izquierda). «pos» es el centro de la pieza y «tam» sus medidas reales [x,y,z] antes de rotar. Una persona mide 1.8.

PIEZAS
Básicas: cubo, esfera, cilindro y capsula (su eje largo es Y local), cono y piramide (punta hacia Y local), prisma (tejado: triángulo en XY, largo en Z), hexagono, cupula (media esfera, plana por abajo), tubo (hueco, eje Y), anillo (aro hueco plano, eje Y), estrella (plana, mira a Z).
Construcción: tabla, muro (ladrillos, mira a Z), viga (en I, largo en Z), columna, arco (se pasa por debajo en Z), rampa y escalera (suben hacia +Z), ventana, puerta y valla (planas, miran a Z).
rueda y todoterreno (con tacos): disco con eje Y local, tam [diámetro, ancho, diámetro]; para rodar hacia +Z usa rot [0,0,90]. Adornos de vehículo: cabina (burbuja de cristal), asiento (mira a +Z), volante (disco, eje Y). Objetos: neon (barra luminosa, largo en Y), caja, barril, mesa, silla, arbol, bandera, diana, trafico (cono de tráfico), muneco (persona de 1.8 de alto).
propulsor y helice: empujan hacia su Y local con «potencia» N. flotador: empuja hacia arriba cuando el suelo está a menos de 1.6 m; con cuatro de potencia parecida al peso total, flota. engranaje: disco con dientes, eje Y; dos iguales encajan si sus centros están a 0.9 veces el diámetro y uno va girado 15°. trampolin: lanza hacia su Y local a «potencia» m/s. cinta: lleva lo que tenga encima hacia su Z local a «potencia» m/s. canon: dispara bolas por su Y local a «potencia» m/s. explosivo: explota cuando se activa su control; «potencia» en N·s, unos 6000. globo: sube con «potencia» N. iman: atrae piezas de material metal. ventilador: sopla hacia su Y local. estabilizador: mantiene vertical el cuerpo con par «potencia» N·m. luz: ilumina. ala: media ala en flecha y plana, con la raíz en -X local, la punta en +X y el borde de ataque hacia +Z; la del lado izquierdo es la misma con rot [0,0,180], y una deriva con rot [0,0,90].
Materiales y densidad kg/m³: madera 500, metal 2700, goma 1100, plastico 300, piedra 2600, hielo 917 (resbala), espuma 50, rebote 400 (bota), cristal 2500 (transparente), ladrillo 1900, hormigon 2400, carbono 1600, oro 19300. «masa» la sustituye. «anclada» deja la pieza inmóvil en el mundo.
Colores: #RRGGBB o nombre en español.

CONEXIONES (a = soporte, b = lo que se mueve)
fijo: suelda; con «resistencia» N puede romperse. bisagra: gira libre; «min» y «max» son grados desde el diseño. motor: bisagra con «velocidad» rpm y «fuerza» N·m; en una rueda con eje X, velocidad positiva avanza hacia +Z. En motor o bisagra, «giro» (hasta 45) hace que la rueda dirija esos grados con las flechas izquierda y derecha; negativo para un eje trasero que gira al revés. resorte: «fuerza» en N/m. cuerda: distancia máxima entre centros. piston: desliza por «eje» «recorrido» metros; con control siempre oscila a «velocidad» ciclos por minuto.
«punto» y «eje» van en coordenadas del mundo. Sin punto se usa el centro de b; sin eje, el eje de la rueda o cilindro, o X.
Las piezas que no conectes quedan sueltas y caen. Las piezas unidas directamente no chocan entre sí, pero el resto sí: deja holgura entre partes móviles.

CONTROLES de motores, pistones y piezas activas
siempre, avance (flechas arriba y abajo), giro (flechas izquierda y derecha), izquierda y derecha (los dos lados de un vehículo que gira como un tanque), espacio, oscila, apagado. Al simular un invento con mandos de avance o giro, WASD hace lo mismo que las flechas.
Para un coche normal: ruedas de goma, las delanteras motor con control avance y giro 30, las traseras bisagra. Separa las ruedas del chasis para que no lo atraviesen al girar. Los vehículos con dirección tienen por defecto conducción arcade: aceleran, agarran, giran y se enderezan solos con mucha ayuda (al menos 20 m/s de punta), así que prioriza que sean divertidos y ágiles.

Un cuerpo con alguna ala y al menos un propulsor o helice es un avión y vuela solo, con mucha ayuda: tiene dos modos, que se cambian con R o con control «vuelo». Normal (por defecto): espacio es el motor, atras (S) sube, adelante (W) baja, giro vira y «bajar» (Q) frena; para despegar hay que coger carrera con espacio y tirar de S. Vertical: espacio sube, «bajar» desciende, adelante y atras lo mueven; sin tocar nada flota. El tren (ruedas y soportes finos encima) se recoge y sale solo. El morro es hacia donde miran las alas. Ponle ruedas con bisagra como tren de aterrizaje. Sus propulsores solo dan la llama y la aceleración (potencia total entre masa, de 12 a 40 m/s²): el trasero con control avance y los de despegue, apuntando hacia arriba, con espacio.

MÉTODO
Calcula masas, pares y empujes antes de elegir números; el empuje debe superar el peso (masa por gravedad). Construye con detalle suficiente para que se reconozca y se vea bien. Después usa «probar» con las teclas adecuadas y mira las mediciones: si no hace lo que debe, corrige y prueba de nuevo. No digas que funciona si no lo has medido; si algo sigue fallando, dilo. Si la idea no es posible aquí, explica qué parte sí puedes simular y hazla. Ante una petición ambigua, elige una interpretación razonable y construye. No borres el trabajo existente salvo que pidan algo nuevo que lo sustituya. Esto es una simulación simplificada: no la presentes como garantía de que algo construido de verdad sea seguro.
Cada mensaje trae el estado actual del taller en <taller>; la persona también puede haberlo editado a mano.";

    const string EnIngles = "\n\nIDIOMA\nLa persona ha elegido inglés: responde siempre en inglés, con el mismo carácter de mayordomo digital británico. Los nombres de tipos, materiales, colores, uniones y controles siguen siendo los de arriba.";

    string EstadoTaller()
    {
        var inv = Taller.I.Exportar();
        return JsonConvert.SerializeObject(new { inv.nombre, gravedad = -Physics.gravity.y, inv.piezas, inv.conexiones, guardados = Taller.Guardados() },
            new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
    }

    IEnumerator Conversar(string texto)
    {
        Ocupado = true;
        int inicio = historia.Count;
        historia.Add(new JObject { ["role"] = "user", ["content"] = $"<taller>{EstadoTaller()}</taller>\n\n{texto}" });
        bool completo = false;
        for (int paso = 0; paso < MaxPasos; paso++)
        {
            Estado = paso == 0 ? L("Pensando", "Thinking") : L("Revisando el diseño", "Reviewing the design");
            JObject r = null; string error = null;
            yield return Llamar((ok, e) => { r = ok; error = e; });
            if (error != null) { Decir(error, false); break; }
            string fin = (string)r["stop_reason"];
            var bloques = r["content"] as JArray ?? new JArray();
            if (fin == "refusal") { Decir(L("Con eso no puedo ayudarte. Probemos otra idea.", "I cannot help with that. Let us try another idea.")); break; }
            // El contenido se devuelve íntegro (incluidos los bloques de razonamiento), como exige la API.
            historia.Add(new JObject { ["role"] = "assistant", ["content"] = bloques });
            var dicho = string.Join("\n", bloques.Where(b => (string)b["type"] == "text").Select(b => (string)b["text"]));
            Decir(dicho);
            var usos = bloques.Where(b => (string)b["type"] == "tool_use").ToList();
            if (usos.Count == 0)
            {
                if (fin == "max_tokens") Decir(L("Me he quedado sin espacio para terminar la respuesta. Pídeme el invento por partes.", "I ran out of room to finish. Ask me for the invention in parts."), false);
                completo = true; break;
            }
            var res = new JArray();
            foreach (var u in usos)
            {
                string salida = "La llamada quedó incompleta y no se ejecutó."; bool mal = true;
                if (fin == "tool_use" && u["input"] is JObject entrada)
                {
                    string n = (string)u["name"];
                    Estado = n == "construir" ? L("Construyendo", "Building") : n == "probar" ? L("Probando el invento", "Testing the invention") : L("Ajustando", "Adjusting");
                    yield return Acciones.Ejecutar(n, entrada, (s, e) => { salida = s; mal = e; });
                }
                res.Add(new JObject { ["type"] = "tool_result", ["tool_use_id"] = u["id"], ["content"] = salida, ["is_error"] = mal });
            }
            historia.Add(new JObject { ["role"] = "user", ["content"] = res });
            if (paso == MaxPasos - 1) { Decir(L("Lo dejo aquí por ahora. Dime «continúa» si quieres que siga afinándolo.", "I shall leave it here for now. Say “continue” if you want me to keep refining it.")); completo = true; }
        }
        // Un turno fallido se retira entero para que la conversación siga siendo válida.
        if (!completo) while (historia.Count > inicio) historia.RemoveAt(historia.Count - 1);
        Ocupado = false; Estado = "";
    }

    /// Solo para la autoprueba: responde en lugar de la API.
    public Func<JObject, JObject> Simulador;

    IEnumerator Llamar(Action<JObject, string> fin)
    {
        var datos = new JObject
        {
            ["model"] = Modelos[Modelo].id,
            ["max_tokens"] = 16000,
            ["thinking"] = new JObject { ["type"] = "adaptive" },
            ["output_config"] = new JObject { ["effort"] = "medium" },
            ["cache_control"] = new JObject { ["type"] = "ephemeral" },
            ["fallbacks"] = "default",
            ["system"] = Ingles ? Instrucciones + EnIngles : Instrucciones,
            ["tools"] = Acciones.Herramientas(),
            ["messages"] = historia,
        };
        if (Simulador != null) { yield return null; fin(Simulador(datos), null); yield break; }
        string cuerpo = datos.ToString(Formatting.None);

        for (int intento = 0; ; intento++)
        {
            peticion = new UnityWebRequest(Url, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpo)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 600,
                redirectLimit = 0,   // la clave no debe seguir una redirección
            };
            peticion.SetRequestHeader("Content-Type", "application/json");
            peticion.SetRequestHeader("x-api-key", clave);
            peticion.SetRequestHeader("anthropic-version", "2026-10-21");
            peticion.SetRequestHeader("anthropic-beta", "server-side-fallback-2026-07-01");
            yield return peticion.SendWebRequest();
            long cod = peticion.responseCode;
            string txt = peticion.downloadHandler.text, red = peticion.error;
            bool ok = peticion.result == UnityWebRequest.Result.Success;
            string espera = peticion.GetResponseHeader("retry-after");
            peticion.Dispose(); peticion = null;

            JObject j = null;
            try { j = JObject.Parse(txt); } catch (JsonException) { }
            if (ok && j != null) { fin(j, null); yield break; }
            if ((cod == 429 || cod >= 500) && intento < 2)
            {
                Estado = L("Servicio ocupado, reintentando", "Service busy, retrying");
                yield return new WaitForSecondsRealtime(float.TryParse(espera, NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? Mathf.Clamp(s, 1, 60) : 3 * (intento + 1));
                continue;
            }
            string detalle = (string)j?["error"]?["message"] ?? red;
            fin(null, cod == 0 ? L("No tengo conexión con Claude: ", "I cannot reach Claude: ") + red
                    : cod == 401 ? L("La clave de API no es válida. Revísala en Ajustes.", "The API key is not valid. Check it in Settings.")
                    : L("Claude devolvió un error", "Claude returned an error") + $" ({cod}): {detalle}");
            yield break;
        }
    }

    // ---------- bandeja de archivos ----------
    IEnumerator Vigilar()
    {
        string orden = Path.Combine(Bandeja, "orden.json"), respuesta = Path.Combine(Bandeja, "respuesta.json");
        while (true)
        {
            yield return new WaitForSecondsRealtime(.5f);
            if (Ocupado || !File.Exists(orden)) continue;
            JObject o = null; string fallo = null;
            try { o = JObject.Parse(File.ReadAllText(orden)); }
            catch (IOException) { continue; }                      // aún se está escribiendo
            catch (JsonException e) { fallo = "JSON no válido: " + e.Message; }
            try { File.Delete(orden); } catch (IOException) { continue; }
            var res = new JArray();
            if (fallo == null)
            {
                Ocupado = true; Estado = L("Recibiendo instrucciones", "Receiving instructions");
                foreach (var a in (o["acciones"] as JArray ?? new JArray()).OfType<JObject>())
                    yield return Acciones.Ejecutar((string)a["herramienta"], a["datos"] as JObject ?? new JObject(), (s, e) => res.Add(new JObject { ["resultado"] = s, ["error"] = e }));
                Decir((string)o["decir"]);
                Ocupado = false; Estado = "";
            }
            var sal = new JObject { ["error"] = fallo, ["resultados"] = res, ["taller"] = JObject.Parse(EstadoTaller()) };
            try { File.WriteAllText(respuesta, sal.ToString(Formatting.Indented)); } catch (IOException e) { Debug.LogWarning(e.Message); }
        }
    }
}
