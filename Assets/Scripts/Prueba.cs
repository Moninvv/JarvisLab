using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// Autoprueba: JarvisLab.exe -prueba <carpeta> <grupo 1-18>. Mide cada invento de ejemplo, guarda capturas y sale.
public partial class Prueba : MonoBehaviour
{
    string dir; StreamWriter log; int fallos, grupo;

    /// Las pruebas no dependen de lo que la persona tenga elegido, ni lo cambian.
    void Awake() { if (Array.IndexOf(Environment.GetCommandLineArgs(), "-prueba") >= 0) { Idioma.Forzado = false; Interfaz.JarvisForzado = true; } }

    void Start()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-prueba");
        if (i < 0 || i + 1 >= a.Length) { Destroy(this); return; }
        grupo = i + 2 < a.Length && int.TryParse(a[i + 2], out var g) ? g : 4;
        dir = a[i + 1]; Directory.CreateDirectory(dir);
        log = new StreamWriter(Path.Combine(dir, "informe" + grupo + ".txt")) { AutoFlush = true };
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception || m.StartsWith("Sin foto")) { fallos++; log.WriteLine("ERROR " + m + " " + s); } };
        Application.runInBackground = true;
        vozInicial = FindAnyObjectByType<Jarvis>().voz.Activa;
        FindAnyObjectByType<Jarvis>().voz.Activa = false;
        if (grupo != 4) FindAnyObjectByType<Jarvis>().StopAllCoroutines();   // la bandeja es común a todos los procesos
        StartCoroutine(Todo());
    }

    bool vozInicial;
    void Ver(string n, bool ok, string dato) { if (!ok) fallos++; log.WriteLine($"{(ok ? "OK   " : "FALLO")} {n}: {dato}"); }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png")); yield return null; yield return null; }

    IEnumerator Medir(string plantilla, float seg, string teclas, Action<Taller> alFinal)
    {
        var t = Taller.I;
        t.Limpiar();
        FindAnyObjectByType<Jarvis>().Pedir("hazme un " + plantilla);
        yield return new WaitForSeconds(1.2f);
        yield return Foto(plantilla + "_a");
        t.Simular();
        foreach (var k in teclas.Split(' ')) if (k != "") Entrada.Simuladas.Add(k);
        while (t.TiempoSim < seg) yield return new WaitForFixedUpdate();
        alFinal(t);
        yield return Foto(plantilla + "_b");
        Entrada.Simuladas.Clear();
        t.Detener();
    }

    static Vector3 Pos(string id) => Taller.I.piezas[id].transform.position;

    IEnumerator Todo()
    {
        var t = Taller.I; var j = FindAnyObjectByType<Jarvis>();
        yield return new WaitForSeconds(1);
        if (grupo == 1) yield return Foto("inicio");
        Constructor.I.PonerFija(false);
        if (grupo == 9) yield return Volar(t);
        if (grupo == 7) { yield return Gizmos(t); yield return VariasPrueba(t); }
        if (grupo == 8) { yield return CamaraFijaPrueba(t); yield return Blender(t); }
        if (grupo == 6)
        {
            Vehiculo.Forzado = true;
            yield return Suavidad("coche", ""); yield return Suavidad("coche", "derecha");
            yield return Suavidad("cohete", ""); yield return Suavidad("cohete", "izquierda");
            Vehiculo.Forzado = false;
            yield return Suavidad("coche", "");
        }
        if (grupo == 5)
        {
            Vehiculo.Forzado = true;
            float Yaw(Taller x) => Mathf.DeltaAngle(0, x.piezas["chasis"].transform.eulerAngles.y);
            float Vel(Taller x) => x.piezas["chasis"].cuerpo.linearVelocity.magnitude;
            yield return Medir("coche", 1.5f, "adelante", x => Ver("arcade: arranque", Vel(x) > 14 && Mathf.Abs(Pos("chasis").x) < .5f, $"{Vel(x) * 3.6f:0} km/h en 1,5 s, {Pos("chasis")}"));
            yield return Medir("coche", 1.2f, "adelante derecha", x => Ver("arcade: giro", Yaw(x) > 80 && x.piezas["chasis"].transform.up.y > .93f, $"{Yaw(x):0}° en 1,2 s, {Vel(x) * 3.6f:0} km/h, up.y {x.piezas["chasis"].transform.up.y:0.00}"));
            yield return Medir("coche", 1.2f, "atras derecha", x => Ver("arcade: marcha atrás", Yaw(x) < -50 && x.piezas["chasis"].transform.up.y > .93f, $"{Yaw(x):0}°"));
            // Cambio brusco a toda velocidad y luego suelto
            t.Limpiar(); j.Pedir("coche"); t.Simular();
            Entrada.Simuladas.Add("adelante"); yield return new WaitForSeconds(1.5f);
            float minUp = 1;
            for (int k = 0; k < 4; k++)
            {
                Entrada.Simuladas.Remove(k % 2 == 0 ? "izquierda" : "derecha"); Entrada.Simuladas.Add(k % 2 == 0 ? "derecha" : "izquierda");
                for (float q = 0; q < .6f; q += Time.deltaTime) { minUp = Mathf.Min(minUp, t.piezas["chasis"].transform.up.y); yield return null; }
            }
            float vz = Vel(t); Entrada.Simuladas.Clear(); yield return new WaitForSeconds(1.5f);
            Ver("arcade: zigzag sin volcar y frena al soltar", minUp > .9f && vz > 12 && Vel(t) < vz * .6f, $"up.y mínimo {minUp:0.00}, {vz * 3.6f:0} -> {Vel(t) * 3.6f:0} km/h");
            yield return Foto("persecucion");
            var cam = Camera.main.transform; var pv = Camera.main.WorldToViewportPoint(Pos("chasis"));
            Ver("cámara sigue al coche", pv.z > 3 && pv.z < 16 && Mathf.Abs(pv.x - .5f) < .2f && Mathf.Abs(pv.y - .5f) < .3f, pv.ToString());
            // Panza arriba
            var centro = Pos("chasis"); var media = Quaternion.AngleAxis(180, t.piezas["chasis"].transform.forward);
            foreach (var b in t.Vehiculos[0].cuerpos)
            {
                b.position = centro + media * (b.position - centro) + Vector3.up * 1.2f; b.rotation = media * b.rotation;
                b.linearVelocity = b.angularVelocity = Vector3.zero;
            }
            yield return new WaitForSeconds(.6f);
            float volcado = t.piezas["chasis"].transform.up.y;
            yield return new WaitForSeconds(4);
            log.WriteLine($"     (tras volcarlo: up.y {volcado:0.00})");
            Ver("arcade: se endereza solo", t.piezas["chasis"].transform.up.y > .9f, "up.y " + t.piezas["chasis"].transform.up.y);
            t.Detener();
        }
        if (grupo == 1)
        {
            Vehiculo.Forzado = false;   // aquí se mide la física realista
        yield return Medir("coche", 3, "adelante", x => Ver("coche avanza hacia +Z", Pos("chasis").z > 3 && Mathf.Abs(Pos("chasis").x) < 1, Pos("chasis").ToString()));
        yield return Medir("coche", 1.2f, "adelante derecha", x =>
        {
            float y = Mathf.DeltaAngle(0, x.piezas["chasis"].transform.eulerAngles.y);
            float rueda = 90 - Vector3.Angle(x.piezas["rueda_if"].transform.up, x.piezas["chasis"].transform.forward), tras = 90 - Vector3.Angle(x.piezas["rueda_it"].transform.up, x.piezas["chasis"].transform.forward);
            Ver("ruedas delanteras giran y traseras no", Mathf.Abs(rueda) > 15 && Mathf.Abs(tras) < 2, $"delante {rueda:0.0}°, detrás {tras:0.0}°, coche {y:0.0}°");
        });
        yield return Medir("coche", 3, "adelante derecha", x => { float y = Mathf.DeltaAngle(0, x.piezas["chasis"].transform.eulerAngles.y); Ver("coche toma la curva sin volcar", (y > 45 || y < -120) && x.piezas["chasis"].transform.up.y > .95f, y + "° " + Pos("chasis")); });
        yield return Medir("coche", 3, "atras izquierda", x => { float y = Mathf.DeltaAngle(0, x.piezas["chasis"].transform.eulerAngles.y); Ver("marcha atrás con dirección", y > 30 && Pos("chasis").z < -1, y + "° " + Pos("chasis")); });
        yield return Medir("catapulta", 4, "", x => Ver("catapulta lanza hacia +Z", Pos("proyectil").z > 5, Pos("proyectil").ToString()));
        }
        if (grupo == 2)
        {
        yield return Medir("cohete", 3, "espacio", x => Ver("cohete despega", Pos("fuselaje").y > 8, Pos("fuselaje").ToString()));
        yield return Medir("cohete", 2, "", x => Ver("cohete quieto sin Espacio", Mathf.Abs(Pos("fuselaje").y - 2) < .2f, Pos("fuselaje").ToString()));
        yield return Medir("dron", 2, "espacio", x => Ver("dron sube nivelado", Pos("nucleo").y > 1.5f && x.piezas["nucleo"].transform.up.y > .95f, Pos("nucleo") + " masa " + x.piezas["nucleo"].cuerpo.mass));
        yield return Medir("puente", 4, "", x => Ver("puente aguanta", x.Rotas == 0 && Pos("carga").y > .7f, $"rotas {x.Rotas}, carga y={Pos("carga").y:0.00}"));
        }
        if (grupo == 3)
        {
        yield return Medir("domino", 10, "", x => Ver("dominó completo", x.piezas["ficha23"].transform.up.y < .8f, "última ficha up.y=" + x.piezas["ficha23"].transform.up.y));
        yield return Medir("pendulo", 3, "", x => Ver("péndulo mantiene la unión", Mathf.Abs(Vector3.Distance(Pos("barra1"), new Vector3(0, 4.5f, .3f)) - .75f) < .08f, "radio " + Vector3.Distance(Pos("barra1"), new Vector3(0, 4.5f, .3f))));
        }
        if (grupo == 2)
        {
        yield return Medir("torre", 3, "", x => Ver("torre estable", Mathf.Abs(Pos("bloque9_0").y - 3.8f) < .15f, "y=" + Pos("bloque9_0").y));
        yield return Medir("piston", 1.5f, "", x => Ver("pistón sube", Pos("plataforma").y > 1.5f, "y=" + Pos("plataforma").y));

        }
        if (grupo == 4) yield return Funciones(t, j);
        if (grupo >= 10) yield return Mas(t, j);
        Cerrar();
    }

    IEnumerator Funciones(Taller t, Jarvis j)
    {
        // Herramientas de Jarvis
        string r = null; bool e = false; Action<string, bool> fin = (s, b) => { r = s; e = b; };
        yield return Acciones.Ejecutar("construir", JObject.Parse(@"{""nombre"":""globo"",""reemplazar"":true,""piezas"":[{""id"":""cesta"",""tipo"":""cubo"",""pos"":[0,0.5,0],""tam"":[1,1,1],""material"":""espuma""},{""id"":""g"",""tipo"":""globo"",""pos"":[0,4,0],""tam"":[2,2,2],""potencia"":900,""color"":""morado""}],""conexiones"":[{""a"":""g"",""b"":""cesta"",""tipo"":""cuerda""},{""a"":""g"",""b"":""nada"",""tipo"":""fijo""}]}"), fin);
        Ver("construir avisa de errores", !e && t.piezas.Count == 2 && r.Contains("nada"), r.Replace("\n", " "));
        yield return Acciones.Ejecutar("probar", JObject.Parse(@"{""segundos"":2}"), fin);
        var c = JObject.Parse(r)["cuerpos"].First(x => (string)x["pieza"] == "cesta");
        Ver("probar mide y vuelve al diseño", !e && (float)c["desplazamiento"][1] > 1 && !t.Simulando && Mathf.Abs(Pos("cesta").y - .5f) < .01f, r);
        yield return Acciones.Ejecutar("modificar", JObject.Parse(@"{""piezas"":[{""id"":""cesta"",""color"":""rojo"",""pos"":[0,1,0]}]}"), fin);
        Ver("modificar", !e && t.piezas["cesta"].d.tam[0] == 1 && Mathf.Abs(Pos("cesta").y - 1) < .01f, r);
        t.Deshacer(); Ver("deshacer", Mathf.Abs(Pos("cesta").y - .5f) < .01f, Pos("cesta").ToString());
        yield return Acciones.Ejecutar("borrar", JObject.Parse(@"{""ids"":[""g""]}"), fin);
        Ver("borrar quita conexiones", t.piezas.Count == 1 && t.conexiones.Count == 0, r);
        yield return Acciones.Ejecutar("control", JObject.Parse(@"{""orden"":""cargar"",""valor"":""no_existe_zz""}"), fin);
        Ver("cargar inexistente da error", e, r);

        // Órdenes por texto
        t.Limpiar(); j.Pedir("Pon 3 esferas rojas de metal");
        Ver("orden de piezas", t.piezas.Count == 3 && t.piezas.Values.All(p => p.d.tipo == "esfera" && p.d.color == "rojo" && p.d.material == "metal"), t.piezas.Count + " piezas");
        j.Pedir("Jarvis, gravedad en la luna"); Ver("gravedad luna", Mathf.Approximately(Physics.gravity.y, -1.62f), Physics.gravity.y.ToString());
        Acciones.Gravedad(9.81f);
        j.Pedir("hazme un coche"); var b1 = t.piezas["rueda_if"];
        Ver("coche va al lado", t.piezas.Count == 11 && b1.transform.position.x > 3, b1.transform.position.ToString());

        // Guardar y cargar
        string n = "_autoprueba_" + Guid.NewGuid().ToString("N").Substring(0, 6);
        int np = t.piezas.Count, nc = t.conexiones.Count;
        t.Guardar(n); t.Limpiar();
        Ver("guardar y cargar", t.Cargar(n) && t.piezas.Count == np && t.conexiones.Count == nc, np + "/" + nc);
        {
            string ruta = Path.Combine(Taller.Carpeta, n + ".json"), dato = File.ReadAllText(ruta);
            var ap = t.BorrarGuardado(n); bool fuera = !Taller.Guardados().Contains(n) && Taller.EnPapelera().Contains(ap) && t.piezas.Count == 0;
            t.Deshacer(); bool deshace = t.piezas.Count == np;
            bool vuelve = Taller.Recuperar(ap) == n && File.ReadAllText(ruta) == dato && !Taller.EnPapelera().Contains(ap);
            // Lo del taller sin guardar se llama igual por defecto: borrar el archivo no debe tocarlo
            t.nombre = n; ap = t.BorrarGuardado(n); bool respeta = t.piezas.Count == np;
            t.Guardar(n); var otro = Taller.Recuperar(ap); bool nopisa = otro != n && Taller.Guardados().Contains(otro) && Taller.Guardados().Contains(n);
            var a1 = t.BorrarGuardado(otro); bool sigue = t.piezas.Count == np; Taller.Eliminar(a1); bool elimina = !Taller.EnPapelera().Contains(a1);
            Ver("papelera", fuera && deshace && vuelve && respeta && nopisa && sigue && elimina && t.BorrarGuardado("no existe " + n) == null, $"{fuera} {deshace} {vuelve} {respeta} {nopisa} {sigue} {elimina}");
            File.Delete(ruta);
            // Nada de lo nuevo quita lo que ya hay
            {
                string x = "prueba_a_" + Guid.NewGuid().ToString("N").Substring(0, 6); string rx = Path.Combine(Taller.Carpeta, x + ".json");
                t.Limpiar(); j.Pedir("coche"); int c1 = t.piezas.Count, u1 = t.conexiones.Count; t.Guardar(x); string orig = File.ReadAllText(rx); var p1 = Pos("chasis");
                bool carga = t.Cargar(x) && t.piezas.Count == 2 * c1 && t.conexiones.Count == 2 * u1 && Pos("chasis") == p1 && t.Recientes.Count == c1;
                var la = t.Limites(t.piezas.Keys.Except(t.Recientes).ToList()); var lb = t.Limites(t.Recientes); bool lado = lb.min.x > la.max.x + 1;
                string y = t.Guardar(x); bool nopisa2 = y != x && File.ReadAllText(rx) == orig;
                int antesC = t.piezas.Count; string rc = "";
                foreach (var clave in new[] { "nuevo", "reemplazar" })
                    yield return Acciones.Ejecutar("construir", JObject.Parse(@"{""nombre"":""z"",""" + clave + @""":true,""piezas"":[{""id"":""chasis"",""tipo"":""cubo"",""pos"":[0,0.5,0],""tam"":[1,1,1]}]}"), (s, e) => rc = s);
                bool nuevo = t.piezas.Count == antesC + 2 && t.Limites(t.Recientes).min.x > lb.max.x + 1;
                t.Deshacer(); t.Deshacer(); bool des = t.piezas.Count == antesC;
                t.Limpiar(); t.Cargar(x); bool mismo = t.Guardar(x) == x;
                Ver("lo nuevo no reemplaza", carga && lado && nopisa2 && nuevo && des && mismo, $"{carga} {lado} {nopisa2} {nuevo} {des} {mismo} · {rc}");
                File.Delete(rx); File.Delete(Path.Combine(Taller.Carpeta, y + ".json"));
            }
            var ui = FindAnyObjectByType<Interfaz>(); ui.inventos = true; yield return null; yield return Foto("inventos"); ui.verPapelera = true; yield return null; yield return Foto("papelera"); ui.inventos = false;
        }

        // Bandeja
        t.Limpiar();
        string ban = Path.Combine(Application.persistentDataPath, "bandeja");
        File.Delete(Path.Combine(ban, "respuesta.json"));
        File.WriteAllText(Path.Combine(ban, "orden.json"), @"{""decir"":""hola"",""acciones"":[{""herramienta"":""construir"",""datos"":{""piezas"":[{""id"":""x"",""tipo"":""cubo"",""pos"":[0,1,0],""tam"":[1,1,1]}]}}]}");
        yield return new WaitForSeconds(2);
        Ver("bandeja", t.piezas.ContainsKey("x") && File.Exists(Path.Combine(ban, "respuesta.json")), t.piezas.Count + " pieza");

        Ver("voz apagada de inicio", PlayerPrefs.HasKey("voz") || !vozInicial, vozInicial ? "encendida" : "apagada");
        // Voz: se sintetiza de verdad, sin que suene
        AudioListener.volume = 0; j.voz.Activa = true;
        j.voz.Decir("Buenas. Todos los sistemas están en línea.");
        float limite = Time.time + 12; while (!j.voz.Hablando && Time.time < limite) yield return null;
        Ver("voz", j.voz.Hablando && j.voz.Duracion > 1.5f && j.voz.Pico > .2f && j.voz.Pico < 1, $"{j.voz.Nombre}, {j.voz.Duracion:0.0} s, pico {j.voz.Pico:0.00}, espera {12 - (limite - Time.time):0.0} s");
        j.voz.Callar(); Ver("callar", !j.voz.Hablando, ""); j.voz.Activa = false;

        // Diálogo completo con respuestas simuladas
        t.Limpiar(); j.PonerClave("clave-no-valida");
        int llamadas = 0; JObject ultimo = null;
        j.Simulador = q =>
        {
            ultimo = (JObject)q.DeepClone(); llamadas++;
            if (llamadas == 1) return JObject.Parse(@"{""stop_reason"":""tool_use"",""content"":[{""type"":""thinking"",""thinking"":"""",""signature"":""s""},{""type"":""tool_use"",""id"":""t1"",""name"":""construir"",""input"":{""piezas"":[{""id"":""p"",""tipo"":""propulsor"",""pos"":[0,1,0],""tam"":[1,1,1]}]}},{""type"":""tool_use"",""id"":""t2"",""name"":""probar"",""input"":{""segundos"":0.5,""teclas"":[""espacio""]}}]}");
            return JObject.Parse(@"{""stop_reason"":""end_turn"",""content"":[{""type"":""text"",""text"":""Construido y probado.""}]}");
        };
        j.Pedir("hazme algo rarísimo"); while (j.Ocupado) yield return null;
        var ms = (JArray)ultimo["messages"];
        Ver("diálogo con herramientas", llamadas == 2 && t.piezas["p"].d.potencia == 3000 && ms.Count == 3 && ((JArray)ms[2]["content"]).Count == 2 && (string)ms[1]["content"][0]["signature"] == "s" && ((JArray)ultimo["tools"]).Count == 5 && j.chat.Last().texto == "Construido y probado.", ms[2].ToString(Newtonsoft.Json.Formatting.None));
        Ver("modelo elegido", (string)ultimo["model"] == Jarvis.Modelos[j.Modelo].id && Jarvis.Modelos[0].id == "claude-sonnet-5-6", (string)ultimo["model"]);
        j.Simulador = null;
        j.Pedir("esto debe fallar por la clave"); while (j.Ocupado) yield return null;
        Ver("clave incorrecta explicada", j.chat.Last().texto.Contains("clave de API no es válida"), j.chat.Last().texto);
        j.PonerClave(null);

        t.Limpiar(); j.Pedir("coche"); yield return new WaitForSeconds(1.2f);
        Constructor.I.Elegir(t.piezas["rueda_df"]);
        yield return Foto("seleccion");
        FindAnyObjectByType<Interfaz>().ajustes = true;
        yield return Foto("ajustes");
    }

    /// Cuánto bota un coche a velocidad de crucero en terreno llano.
    IEnumerator Suavidad(string cual, string volante)
    {
        var t = Taller.I; t.Limpiar();
        if (cual == "coche") t.Agregar(Plantillas.Crear("coche"), Vector3.zero, new System.Collections.Generic.List<string>());
        else { if (!t.Cargar("coche cohete")) yield break; t.Borrar("rampa_salto"); }
        t.Simular(); Entrada.Simuladas.Add("adelante");
        while (t.TiempoSim < 2) yield return new WaitForFixedUpdate();
        float min = 99, max = -99, vv = 0, aire = 0, ang = 0; int n = 0; var rb = t.piezas["chasis"].cuerpo;
        if (volante != "") { Entrada.Simuladas.Add(volante); while (t.TiempoSim < 2.4f) yield return new WaitForFixedUpdate(); }
        while (t.TiempoSim < 4.5f)
        {
            float y = rb.position.y; min = Mathf.Min(min, y); max = Mathf.Max(max, y); vv += rb.linearVelocity.y * rb.linearVelocity.y; n++;
            ang = Mathf.Max(ang, Vector3.Angle(rb.rotation * Vector3.up, Vector3.up));
            foreach (var r in t.piezas.Values) if (r.d.tipo == "rueda" && r.cuerpo.position.y > r.d.tam[0] / 2 + .01f) aire += .25f;
            yield return new WaitForFixedUpdate();
        }
        float bote = (max - min) * 100;
        Ver($"rueda suave: {cual} {volante}{(Vehiculo.Arcade ? "" : " realista")}", bote < 1.5f && aire / n < .02f, $"bote {bote:0.0} cm, vel. vertical {Mathf.Sqrt(vv / n):0.000} m/s, ruedas en el aire {aire / n * 100:0}%, inclinación {ang:0.0}°, {rb.linearVelocity.magnitude * 3.6f:0} km/h");
        Entrada.Simuladas.Clear(); t.Detener();
    }

    /// Arrastra las asas de verdad, con coordenadas de pantalla.
    IEnumerator Gizmos(Taller t)
    {
        var g = Constructor.I.gizmo; var con = Constructor.I; con.enabled = false;
        var cam = Camera.main; cam.transform.SetPositionAndRotation(new Vector3(5, 5, -7), Quaternion.LookRotation(new Vector3(-5, -4, 7)));
        Vector2 S(Vector3 w) => cam.WorldToScreenPoint(w);
        void Tirar(Gizmo.Tipo tipo, bool todo, string id, int asa, Func<Vector3> hasta, float gr = 0)
        {
            g.tipo = tipo; g.Todo = todo; con.Elegir(t.piezas[id]); g.Fijar(t.piezas[id]);
            Vector2 a = S(g.Punto(asa, gr)), b = S(hasta());
            g.Empezar(asa, a); for (int i = 1; i <= 8; i++) g.Arrastrar(Vector2.Lerp(a, b, i / 8f)); g.Soltar();
        }
        void Cubos()
        {
            t.Limpiar(); var inv = new InventoDatos();
            var a = Catalogo.Nueva("cubo"); a.id = "a"; a.pos = new[] { 0, .5f, 0 }; var b = Catalogo.Nueva("cubo"); b.id = "b"; b.pos = new[] { 0, 1.5f, 0 };
            inv.piezas.Add(a); inv.piezas.Add(b); inv.conexiones.Add(new ConexionDatos { a = "a", b = "b" });
            t.Agregar(inv, Vector3.zero, new System.Collections.Generic.List<string>());
        }
        bool Cerca(Vector3 a, Vector3 b, float m = .11f) => (a - b).magnitude < m;

        Cubos(); Tirar(Gizmo.Tipo.Mover, true, "b", 0, () => g.Punto(0) + Vector3.right * 2);
        Ver("mover todo en X", Cerca(Pos("a"), new Vector3(2, .5f, 0)) && Cerca(Pos("b"), new Vector3(2, 1.5f, 0)), Pos("a") + " " + Pos("b"));
        t.Deshacer(); Ver("deshacer arrastre", Cerca(Pos("a"), new Vector3(0, .5f, 0), .01f), Pos("a").ToString());
        Tirar(Gizmo.Tipo.Mover, false, "b", 1, () => g.Punto(1) + Vector3.up);
        Ver("mover una pieza en Y", Cerca(Pos("a"), new Vector3(0, .5f, 0)) && Cerca(Pos("b"), new Vector3(0, 2.5f, 0)), Pos("a") + " " + Pos("b"));
        Cubos(); Tirar(Gizmo.Tipo.Mover, true, "a", 1, () => g.Punto(1) + Vector3.down * 2);
        Ver("no atraviesa el suelo", Pos("a").y > .49f, Pos("a").ToString());
        Tirar(Gizmo.Tipo.Girar, true, "a", 1, () => g.Punto(1, 45)); float yaw = Mathf.DeltaAngle(0, t.piezas["b"].transform.eulerAngles.y);
        Ver("girar en Y", Mathf.Abs(yaw - 45) < 1, yaw + "°");
        Cubos(); Tirar(Gizmo.Tipo.Tamano, false, "a", 0, () => g.Punto(0) + Vector3.right);
        Ver("estirar deja fija la otra cara", Mathf.Abs(t.piezas["a"].d.tam[0] - 2) < .11f && Mathf.Abs(t.piezas["a"].Limites().min.x + .5f) < .02f && t.piezas["b"].d.tam[0] == 1, $"ancho {t.piezas["a"].d.tam[0]}, borde {t.piezas["a"].Limites().min.x}");

        // Coche entero al doble: debe seguir funcionando
        t.Limpiar(); t.Agregar(Plantillas.Crear("coche"), Vector3.zero, new System.Collections.Generic.List<string>());
        float masa = t.piezas["chasis"].Masa;
        g.tipo = Gizmo.Tipo.Tamano; g.Todo = true; con.Elegir(t.piezas["chasis"]); g.Fijar(t.piezas["chasis"]);
        var c0 = S(g.Punto(3)); g.Empezar(3, c0); g.Arrastrar(c0 + Vector2.right * Screen.height * .1f); g.Arrastrar(c0 + Vector2.right * Screen.height * .2f); g.Soltar();
        Ver("agrandar invento x2", Mathf.Abs(t.piezas["chasis"].d.tam[0] - 3) < .01f && Mathf.Abs(t.piezas["chasis"].Masa / masa - 8) < .1f && Mathf.Abs(t.Limites().min.y) < .02f, $"ancho {t.piezas["chasis"].d.tam[0]}, masa x{t.piezas["chasis"].Masa / masa:0.0}, suelo {t.Limites().min.y:0.000}");
        Vehiculo.Forzado = true; t.Simular(); Entrada.Simuladas.Add("adelante"); while (t.TiempoSim < 2) yield return new WaitForFixedUpdate();
        Ver("coche x2 conduce", Pos("chasis").z > 15 && t.piezas["chasis"].transform.up.y > .99f, Pos("chasis").ToString());
        Entrada.Simuladas.Clear(); t.Detener();
        Tirar(Gizmo.Tipo.Tamano, false, "rueda_if", 0, () => g.Punto(0) + (g.Punto(0) - Pos("rueda_if")).normalized * .5f);
        var r = t.piezas["rueda_if"].d.tam; Ver("rueda sigue redonda", r[0] == r[2] && r[0] > 1.7f && t.Limites().min.y > -.01f, string.Join(" ", r) + " suelo " + t.Limites().min.y);

        Cubos(); con.Elegir(t.piezas["b"]); con.modo = Constructor.Modo.Seleccionar;
        foreach (Gizmo.Tipo k in Enum.GetValues(typeof(Gizmo.Tipo))) { g.tipo = k; g.todo[(int)k] = k != Gizmo.Tipo.Tamano; g.Ocultar(); g.Fijar(t.piezas["b"]); yield return Foto("gizmo_" + k); }
        con.enabled = true;
    }

    IEnumerator CamaraFijaPrueba(Taller t)
    {
        var con = Constructor.I; var f = con.camaraFija; var cam = Camera.main; Vehiculo.Forzado = true;
        Vector3 Ver2() => cam.WorldToViewportPoint(f.Objetivo.transform.position);
        bool Centrado(Vector3 v, float m = .02f) => v.z > 0 && Mathf.Abs(v.x - .5f) < m && Mathf.Abs(v.y - .5f) < m;
        float Dist() => Vector3.Distance(cam.transform.position, f.Objetivo.transform.position);
        IEnumerator Correr(float s) { for (float q = 0; q < s; q += Time.deltaTime) yield return null; }
        void Poner(string cual) { con.Elegir(null); t.Limpiar(); t.Agregar(Plantillas.Crear(cual), Vector3.zero, new System.Collections.Generic.List<string>()); t.nombre = cual; }

        cam.transform.SetPositionAndRotation(new Vector3(6, 5, -8), Quaternion.Euler(25, -35, 0));
        Poner("coche"); yield return null; var antes = cam.transform.position;
        con.PonerFija(true); t.Simular(); yield return Correr(.05f);
        Ver("cámara fija: engancha sin salto", (cam.transform.position - antes).magnitude < 1.5f, $"{(cam.transform.position - antes).magnitude:0.00} m");
        Entrada.Simuladas.Add("adelante"); yield return Correr(1.5f);
        // Suavidad a toda velocidad: ni se aleja ni tiembla
        float dmin = 999, dmax = 0, peor = 0;
        for (float q = 0; q < 1.5f; q += Time.deltaTime) { yield return null; float d = Dist(); dmin = Mathf.Min(dmin, d); dmax = Mathf.Max(dmax, d); var v = Ver2(); peor = Mathf.Max(peor, Mathf.Max(Mathf.Abs(v.x - .5f), Mathf.Abs(v.y - .5f))); }
        Ver("cámara fija: sigue al coche en recta", dmax - dmin < .05f && peor < .02f, $"distancia {dmin:0.00}-{dmax:0.00} m, descentrado máx {peor:0.000}, {f.Objetivo.linearVelocity.magnitude * 3.6f:0} km/h");
        yield return Foto("fija_coche");
        float d0 = Dist(); f.Zoom(-12); yield return Correr(1.2f);
        Ver("cámara fija: alejar en marcha", Dist() > d0 * 3.5f && Centrado(Ver2()), $"{d0:0.0} -> {Dist():0.0} m");
        yield return Foto("fija_lejos");
        f.Zoom(12); f.Girar(90, 0); yield return Correr(1f);
        Ver("cámara fija: girar en marcha", Mathf.Abs(Dist() - d0) < .3f && Centrado(Ver2()), $"{Dist():0.0} m, {Ver2()}");
        // En curva mantiene el lado elegido respecto al coche
        Vector3 Lado() => Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(t.piezas["chasis"].transform.forward, Vector3.up))) * (cam.transform.position - f.Objetivo.transform.position);
        var l0 = Lado(); Entrada.Simuladas.Add("derecha"); yield return Correr(1.5f); Entrada.Simuladas.Remove("derecha"); yield return Correr(1f); var l1 = Lado();
        Ver("cámara fija: gira con el coche", Vector3.Angle(l0, l1) < 8 && Centrado(Ver2()), $"{Vector3.Angle(l0, l1):0.0}° de diferencia tras la curva");
        f.Mover(new Vector3(.3f, .1f, 0)); yield return Correr(1f); var v1 = Ver2(); yield return Correr(.5f); var v2 = Ver2();
        Ver("cámara fija: mover la vista y que se quede", v1.x < .45f && (v1 - v2).magnitude < .05f, $"{v1} {v2}");
        f.Centrar(); yield return Correr(1f); var atras = Lado();
        Ver("cámara fija: C centra detrás", Centrado(Ver2()) && atras.z < -3 && Mathf.Abs(atras.x) < .6f, $"{Ver2()} {atras}");
        float guardada = f.Distancia; Entrada.Simuladas.Clear(); t.Detener(); yield return null; yield return null;
        Ver("cámara fija: al parar vuelve", (cam.transform.position - antes).magnitude < .3f, $"{(cam.transform.position - antes).magnitude:0.00} m");
        t.Simular(); yield return Correr(.1f);
        Ver("cámara fija: recuerda la vista", con.Fija && Mathf.Abs(f.Distancia - guardada) < .01f, f.Distancia.ToString("0.00"));
        // Apagarla en marcha devuelve la persecución normal
        Entrada.Simuladas.Add("adelante"); yield return Correr(1); con.PonerFija(false); yield return Correr(1.5f);
        var pv = cam.WorldToViewportPoint(Pos("chasis")); Ver("cámara fija: apagar vuelve a la normal", !f.Objetivo && pv.z > 3 && pv.z < 16, pv.ToString());
        Entrada.Simuladas.Clear(); t.Detener(); yield return null;

        Poner("cohete"); con.PonerFija(true); t.Simular(); Entrada.Simuladas.Add("espacio"); yield return Correr(4);
        float alto = f.Objetivo.transform.position.y;
        Ver("cámara fija: sigue al cohete", alto > 15 && Centrado(Ver2()), $"altura {alto:0} m, {Ver2()}");
        yield return Foto("fija_cohete");
        Entrada.Simuladas.Clear(); t.Detener(); yield return null;
        // Elegir otra pieza y no moverse mientras se agarra algo
        Poner("domino"); t.Simular(); yield return Correr(.3f);
        var otra = t.piezas.Values.Last(p => p.cuerpo && !p.cuerpo.isKinematic); f.Enganchar(otra); yield return Correr(1f);
        Ver("cámara fija: elegir otra pieza", f.Objetivo == otra.cuerpo && Centrado(Ver2()), otra.d.id + " " + Ver2());
        t.Detener(); yield return null; yield return null; con.PonerFija(false); Vehiculo.Forzado = null;
        Ver("cámara fija: niebla restaurada", RenderSettings.fogEndDistance == 160 && cam.farClipPlane == 400, RenderSettings.fogEndDistance.ToString());
    }

    /// Recuadro, Ctrl+clic y copiar/pegar, pasando por el mismo código que el ratón de verdad.
    IEnumerator VariasPrueba(Taller t)
    {
        var con = Constructor.I; con.enabled = false; con.gizmo.Ocultar(); con.gizmo.tipo = Gizmo.Tipo.Mover; con.gizmo.Todo = true; con.modo = Constructor.Modo.Seleccionar;
        var cam = Camera.main; cam.transform.SetPositionAndRotation(new Vector3(2, 9, -11), Quaternion.Euler(38, 0, 0));
        Vector2 S(string id) => cam.WorldToScreenPoint(Pos(id));
        void Clic(Vector2 p, bool ctrl = false) { con.Raton(true, true, p, ctrl, false); con.Raton(false, true, p + Vector2.one, ctrl, false); con.Raton(false, false, p + Vector2.one, ctrl, false); }
        void Tirar(Vector2 a, Vector2 b, bool ctrl = false, bool soltar = true) { con.Raton(true, true, a, ctrl, false); for (int i = 1; i <= 8; i++) con.Raton(false, true, Vector2.Lerp(a, b, i / 8f), ctrl, false); if (soltar) con.Raton(false, false, b, ctrl, false); }
        void Caja(System.Collections.Generic.IEnumerable<string> ids, float m, bool ctrl = false, bool soltar = true)
        {
            var q = ids.Select(S).ToList();
            Tirar(new Vector2(q.Min(x => x.x) - m, q.Min(x => x.y) - m), new Vector2(q.Max(x => x.x) + m, q.Max(x => x.y) + m), ctrl, soltar);
        }
        t.Limpiar(); var coche = t.Agregar(Plantillas.Crear("coche"), Vector3.zero, new System.Collections.Generic.List<string>());
        var cu = Catalogo.Nueva("cubo"); cu.id = "suelto"; cu.pos = new[] { 5f, .5f, 0 }; var inv = new InventoDatos(); inv.piezas.Add(cu); t.Agregar(inv, Vector3.zero, new System.Collections.Generic.List<string>());
        int n = coche.Count, u = t.conexiones.Count; yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();

        Caja(coche, 60, false, false); yield return Foto("recuadro");
        Ver("recuadro elige el coche entero", con.Recuadro != null && con.IdsGrupo.SetEquals(coche), $"{con.Grupo.Count} de {n}");
        con.Raton(false, false, Vector2.zero, false, false);
        Clic(S("suelto"), true); bool sumo = con.Grupo.Count == n + 1; Clic(S("suelto"), true);
        Ver("Ctrl+clic suma y quita", sumo && con.IdsGrupo.SetEquals(coche), $"suma {sumo}, quedan {con.Grupo.Count}");

        con.Copiar(); con.Pegar(S("chasis")); var nuevas = con.IdsGrupo; yield return new WaitForFixedUpdate();
        var viejo = t.Limites(coche); var nuevo = t.Limites(nuevas); nuevo.Expand(-.03f);
        Ver("copiar y pegar", nuevas.Count == n && !nuevas.Overlaps(coche) && t.conexiones.Count == u * 2 && !nuevo.Intersects(viejo) && !nuevo.Intersects(t.piezas["suelto"].Limites()), $"{t.piezas.Count} piezas, {t.conexiones.Count} uniones, pegado en {nuevo.center}");
        yield return Foto("pegado");
        string ch2 = nuevas.First(x => x.StartsWith("chasis")); float z1 = Pos("chasis").z, z2 = Pos(ch2).z;
        Vehiculo.Forzado = true; t.Simular(); Entrada.Simuladas.Add("adelante"); while (t.TiempoSim < 1.5f) yield return new WaitForFixedUpdate();
        Ver("la copia también conduce", Pos("chasis").z - z1 > 8 && Pos(ch2).z - z2 > 8, $"{Pos("chasis").z - z1:0.0} m y {Pos(ch2).z - z2:0.0} m");
        Entrada.Simuladas.Clear(); t.Detener(); yield return new WaitForFixedUpdate();

        con.ElegirVarias(nuevas.Select(x => t.piezas[x])); con.BorrarElegidas();
        Ver("borrar varias", t.piezas.Count == n + 1 && t.conexiones.Count == u && con.Grupo.Count == 0, $"{t.piezas.Count} piezas, {t.conexiones.Count} uniones");
        t.Deshacer(); Ver("deshacer borrado", t.piezas.Count == 2 * n + 1 && t.conexiones.Count == u * 2, t.piezas.Count + " piezas"); t.Deshacer();
        yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();

        var a0 = Pos("suelto"); Clic(S("suelto")); Ver("un clic no mueve la pieza", Pos("suelto") == a0 && con.Grupo.Count == 1, Pos("suelto").ToString());
        con.ElegirVarias(new[] { t.piezas["suelto"], t.piezas["rueda_dt"] }); var r0 = Pos("rueda_dt"); var c0 = Pos("chasis");
        Tirar(S("suelto"), S("suelto") + new Vector2(120, 0)); var dm = Pos("suelto") - a0;
        Ver("arrastrar mueve solo las elegidas", dm.x > .5f && (Pos("rueda_dt") - r0 - dm).magnitude < .01f && Pos("chasis") == c0 && con.Grupo.Count == 2, dm.ToString());
        t.Deshacer(); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();

        Caja(new[] { "suelto" }, 12); con.Copiar(); int antes = t.piezas.Count; con.Pegar(null);
        Ver("recuadro de una sola pieza", t.piezas.Count == antes + 1, (t.piezas.Count - antes) + " pegada");
        con.Elegir(t.piezas["chasis"]); con.Copiar(); antes = t.piezas.Count; con.Pegar(null);
        Ver("un clic copia todo lo unido", t.piezas.Count == antes + n, (t.piezas.Count - antes) + " pegadas");
        con.Elegir(t.piezas["chasis"]); con.Cortar(); bool fuera = !t.piezas.ContainsKey("chasis") && t.piezas.Values.Count(p => p.d.tipo == "rueda") == 4;
        t.Limpiar(); con.Pegar(null); Ver("cortar y pegar en otro invento", fuera && t.piezas.Count == n && t.conexiones.Count == u, $"{t.piezas.Count} piezas, {t.conexiones.Count} uniones");

        // Agrandar el grupo pegado con el tirador central
        var g = con.gizmo; g.tipo = Gizmo.Tipo.Tamano; g.Fijar(con.Seleccion); float an = t.piezas["chasis"].d.tam[0]; var p0 = (Vector2)cam.WorldToScreenPoint(g.Punto(3));
        g.Empezar(3, p0); g.Arrastrar(p0 + Vector2.right * Screen.height * .2f); g.Soltar();
        Ver("agrandar varias a la vez", Mathf.Abs(t.piezas["chasis"].d.tam[0] / an - 2) < .02f && con.Grupo.Count == n && t.Limites().min.y > -.01f, $"x{t.piezas["chasis"].d.tam[0] / an:0.00}, {con.Grupo.Count} elegidas");
        g.tipo = Gizmo.Tipo.Mover; g.Ocultar(); con.Elegir(null); con.enabled = true; Vehiculo.Forzado = null;
    }

    /// Teclado y rueda, sustituyendo solo la lectura del aparato.
    IEnumerator Blender(Taller t)
    {
        var con = Constructor.I; var cam = Camera.main; var c = cam.transform; Vehiculo.Forzado = true; con.PonerFija(false);
        var teclas = new System.Collections.Generic.HashSet<KeyCode>(); bool rueda = false; int boton = 2; var raton = new Vector2(Screen.width / 2, Screen.height * .45f);
        Entrada.Tecla = k => teclas.Contains(k); Entrada.Boton = b => b == boton && rueda; Entrada.Raton = () => raton;
        IEnumerator Correr(float s) { for (float q = 0; q < s; q += Time.deltaTime) yield return null; }
        IEnumerator Arrastrar(Vector2 d) { rueda = true; yield return null; yield return null; for (int i = 0; i < 15; i++) { raton += d / 15; yield return null; } yield return null; rueda = false; raton = new Vector2(Screen.width / 2, Screen.height * .45f); yield return null; yield return null; }
        t.Limpiar(); t.Agregar(Plantillas.Crear("coche"), Vector3.zero, new System.Collections.Generic.List<string>()); con.modo = Constructor.Modo.Seleccionar; con.gizmo.tipo = Gizmo.Tipo.Mover; con.gizmo.Todo = true;
        con.Elegir(t.piezas["chasis"]); con.Encuadrar(null); yield return Correr(2.5f);

        var o = t.Limites(con.gizmo.Ids(con.Seleccion)).center; Vector3 V() => cam.WorldToViewportPoint(o);
        var p0 = c.position; var v0 = V(); float d0 = Vector3.Distance(p0, o), y0 = c.eulerAngles.y;
        yield return Arrastrar(new Vector2(Screen.height * .3f, 0));
        Ver("rueda pulsada gira alrededor", Mathf.Abs(Vector3.Distance(c.position, o) - d0) < .05f && ((Vector2)(V() - v0)).magnitude < .01f && Mathf.Abs(Mathf.DeltaAngle(y0, c.eulerAngles.y) - 60) < 2, $"{Mathf.DeltaAngle(y0, c.eulerAngles.y):0.0}°, distancia {d0:0.00} -> {Vector3.Distance(c.position, o):0.00}, {V()}");
        yield return Arrastrar(new Vector2(0, Screen.height)); bool suelo = c.position.y >= .15f;
        yield return Arrastrar(new Vector2(0, -Screen.height * .2f));
        Ver("girar no atraviesa el suelo", suelo && ((Vector2)(V() - v0)).magnitude < .02f, $"altura {c.position.y:0.00}, {V()}");
        v0 = V(); var r0 = c.rotation; teclas.Add(KeyCode.LeftShift); yield return Arrastrar(new Vector2(100, 40)); teclas.Clear();
        var dp = (Vector2)(V() - v0) * new Vector2(Screen.width, Screen.height);
        Ver("Mayús + rueda desplaza con el ratón", Quaternion.Angle(r0, c.rotation) < .1f && (dp - new Vector2(100, 40)).magnitude < 12, $"se movió {dp} px de (100, 40)");
        d0 = Vector3.Distance(c.position, o); con.Acercar(3); yield return Correr(.6f); float d1 = Vector3.Distance(c.position, o); con.Acercar(-3); yield return Correr(.6f);
        Ver("rueda acerca y aleja", d1 < d0 * .8f && Vector3.Distance(c.position, o) > d1 * 1.2f, $"{d0:0.0} -> {d1:0.0} -> {Vector3.Distance(c.position, o):0.0} m");
        con.Encuadrar(null); yield return Correr(2.5f);
        p0 = c.position; var fr = Vector3.ProjectOnPlane(c.forward, Vector3.up).normalized; var z0 = Pos("chasis"); teclas.Add(KeyCode.W); yield return Correr(.5f); teclas.Clear(); yield return null; var mv = c.position - p0;
        Ver("W avanza a ras de suelo", Mathf.Abs(mv.y) < .01f && Vector3.Dot(mv, fr) > 3 && Pos("chasis") == z0, mv.ToString());

        // Conduciendo, WASD es del coche y la rueda gira la vista sin perderlo
        t.Simular(); yield return Correr(.1f); teclas.Add(KeyCode.W); yield return Correr(1.5f);
        Ver("W conduce al simular", Pos("chasis").z > 8 && !con.Fija, Pos("chasis").ToString());
        teclas.Add(KeyCode.D); yield return Correr(.7f); teclas.Remove(KeyCode.D); float yaw = t.piezas["chasis"].transform.eulerAngles.y; Ver("D gira a la derecha", yaw > 30 && yaw < 180, $"{yaw:0}°");
        var pv = cam.WorldToViewportPoint(Pos("chasis")); y0 = Mathf.DeltaAngle(t.piezas["chasis"].transform.eulerAngles.y, c.eulerAngles.y);
        yield return Arrastrar(new Vector2(Screen.height * .4f, 0)); yield return Correr(1); pv = cam.WorldToViewportPoint(Pos("chasis")); float y1 = Mathf.DeltaAngle(t.piezas["chasis"].transform.eulerAngles.y, c.eulerAngles.y);
        Ver("girar la vista conduciendo", con.Fija && Mathf.Abs(pv.x - .5f) < .05f && Mathf.Abs(pv.y - .5f) < .05f && Mathf.Abs(Mathf.DeltaAngle(y0, y1)) > 50, $"{Mathf.DeltaAngle(y0, y1):0}° alrededor, {pv}, {t.piezas["chasis"].cuerpo.linearVelocity.magnitude * 3.6f:0} km/h");
        // El botón derecho hace lo mismo, también arrancando desde la persecución, y W sigue conduciendo
        boton = 1; con.PonerFija(false); yield return Correr(1); y0 = Mathf.DeltaAngle(t.piezas["chasis"].transform.eulerAngles.y, c.eulerAngles.y);
        yield return Arrastrar(new Vector2(Screen.height * .4f, 0)); yield return Correr(1); pv = cam.WorldToViewportPoint(Pos("chasis")); y1 = Mathf.DeltaAngle(t.piezas["chasis"].transform.eulerAngles.y, c.eulerAngles.y);
        Ver("botón derecho gira la vista simulando", con.Fija && Mathf.Abs(pv.x - .5f) < .05f && Mathf.Abs(pv.y - .5f) < .05f && Mathf.Abs(Mathf.DeltaAngle(y0, y1)) > 50 && t.piezas["chasis"].cuerpo.linearVelocity.magnitude > 17, $"{Mathf.DeltaAngle(y0, y1):0}° alrededor, {pv}, {t.piezas["chasis"].cuerpo.linearVelocity.magnitude * 3.6f:0} km/h");
        boton = 2; teclas.Clear(); t.Detener(); con.PonerFija(false); yield return null; yield return null;

        t.Limpiar(); t.Agregar(Plantillas.Crear("domino"), Vector3.zero, new System.Collections.Generic.List<string>()); t.Simular(); yield return Correr(.2f);
        p0 = c.position; teclas.Add(KeyCode.W); yield return Correr(.4f); teclas.Clear(); Ver("sin nada que conducir, W te mueve", (c.position - p0).magnitude > 2, (c.position - p0).ToString());
        t.Detener(); yield return null; yield return Foto("controles");
        Entrada.Tecla = Input.GetKey; Entrada.Boton = Input.GetMouseButton; Entrada.Raton = () => Input.mousePosition; Vehiculo.Forzado = null;
    }

    IEnumerator Volar(Taller t)
    {
        var con = Constructor.I; var cam = Camera.main; var c = cam.transform; var S = Entrada.Simuladas;
        File.WriteAllText(Path.Combine(dir, "avion.json"), Newtonsoft.Json.JsonConvert.SerializeObject(Plantillas.Crear("F-35")));
        IEnumerator Seg(float s) { float f = t.TiempoSim + s; while (t.TiempoSim < f) yield return new WaitForFixedUpdate(); }
        foreach (var pide in new[] { "hazme un F-35", "f35", "hazme un avión", "un avión como el F-35" })
        { t.Limpiar(); FindAnyObjectByType<Jarvis>().Pedir(pide); Ver("pedir: " + pide, t.piezas.Count == 32 && t.conexiones.Count == 31 && t.nombre == "F-35", t.piezas.Count + " piezas"); }
        var ui0 = FindAnyObjectByType<Interfaz>(); ui0.inventos = true; yield return null; yield return Foto("ejemplos"); ui0.inventos = false;
        t.Limpiar(); t.Agregar(Plantillas.Crear("F-35"), Vector3.zero, new System.Collections.Generic.List<string>()); con.Elegir(null);
        var ui = FindAnyObjectByType<Interfaz>(); ui.enabled = false; con.enabled = false;
        foreach (var (n, p) in new[] { ("avion_delante", new Vector3(6, 4, 8.5f)), ("avion_detras", new Vector3(-6, 4.5f, -9)), ("avion_arriba", new Vector3(0, 13, -.1f)) })
        { c.position = p; c.rotation = Quaternion.LookRotation(new Vector3(0, 1.4f, 0) - p); yield return Foto(n); }
        ui.enabled = con.enabled = true;
        Rigidbody R() => t.piezas["fuselaje"].cuerpo; float Y() => Pos("fuselaje").y; Vector3 Up() => t.piezas["fuselaje"].transform.up; float Vh() => new Vector2(R().linearVelocity.x, R().linearVelocity.z).magnitude;
        float y0 = Y(); t.Simular(); yield return Seg(1.5f);
        var av = t.Vehiculos.Count == 1 ? t.Vehiculos[0] as Avion : null;
        Ver("avión quieto en el suelo", av != null && Mathf.Abs(Y() - y0) < .06f && Up().y > .998f && Vh() < .1f, $"altura {Y():0.00} (diseño {y0:0.00}), up.y {Up().y:0.000}");
        if (av == null) yield break;
        Pieza Ru(string id) => t.piezas[id]; float Tren(string id) => Vector3.Dot(Ru(id).transform.position - t.piezas["fuselaje"].transform.position, Up()); bool Vis(string id) => Ru(id).GetComponentsInChildren<Renderer>().All(q => q.enabled);
        float g0 = Tren("rueda_i"), p0 = Tren("pata_f");
        // --- modo normal: Espacio motor, S sube, W baja ---
        Avion.Vertical = false; S.Add("atras"); yield return Seg(.6f); bool parado = !av.EnVuelo && Y() < y0 + .1f; S.Clear();
        S.Add("espacio"); yield return Seg(1.6f); bool rodando = !av.EnVuelo && Vh() > 25 && av.Recogido == 0; S.Add("atras"); yield return Seg(.35f); yield return Foto("avion_tren"); yield return Seg(1.6f); float y1 = Y(); float cab = Mathf.DeltaAngle(0, t.piezas["fuselaje"].transform.eulerAngles.x);
        Ver("normal: despega en carrera con S", parado && rodando && y1 > 15 && cab < -10, $"{parado} {rodando}, altura {y1:0}, cabeceo {cab:0}°");
        yield return new WaitForEndOfFrame();   // las ruedas se colocan al dibujar
        Ver("tren recogido", av.Recogido == 1 && !Vis("rueda_i") && !Vis("rueda_f") && !Vis("pata_f") && Mathf.Abs(Tren("rueda_i")) < .1f && Vis("fuselaje") && Vis("ala_i"), $"rueda {g0:0.00} -> {Tren("rueda_i"):0.00}, pata {p0:0.00} -> {Tren("pata_f"):0.00}");
        S.Remove("atras"); yield return Seg(2); float y2 = Y(); yield return Seg(1); yield return Foto("avion_vuelo"); var pv = cam.WorldToViewportPoint(Pos("fuselaje"));
        Ver("normal: nivela y acelera", Mathf.Abs(Y() - y2) < .5f && Vh() > 80 && Up().y > .99f, $"{Vh() * 3.6f:0} km/h, altura {y2:0.0} -> {Y():0.0}");
        Ver("cámara sigue al avión", pv.z > 6 && pv.z < 32 && Mathf.Abs(pv.x - .5f) < .15f && Mathf.Abs(pv.y - .5f) < .3f, pv.ToString());
        S.Add("derecha"); yield return Seg(1.5f); float yaw = t.piezas["fuselaje"].transform.eulerAngles.y, inc = Mathf.DeltaAngle(0, t.piezas["fuselaje"].transform.eulerAngles.z); yield return Foto("avion_giro"); S.Clear();
        Ver("normal: vira inclinándose", yaw > 45 && yaw < 160 && inc < -25 && Mathf.Abs(Y() - y2) < 3, $"rumbo {yaw:0}°, alabeo {inc:0}°");
        yield return Seg(1); y2 = Y(); S.Add("adelante"); yield return Seg(.8f); cab = Mathf.DeltaAngle(0, t.piezas["fuselaje"].transform.eulerAngles.x); Ver("normal: W baja", Y() < y2 - 8 && cab > 5, $"{y2:0} -> {Y():0} m, cabeceo {cab:0}°");
        float lim = t.TiempoSim + 14; while (av.EnVuelo && t.TiempoSim < lim) yield return new WaitForFixedUpdate(); float vt = R().linearVelocity.y; S.Clear(); S.Add("bajar"); yield return Seg(4); S.Clear();
        Ver("normal: aterriza y frena", !av.EnVuelo && av.Recogido == 0 && Mathf.Abs(Y() - y0) < .08f && Up().y > .998f && vt > -4 && Vh() < 2, $"tocó a {vt:0.0} m/s, altura {Y():0.00}, {Vh() * 3.6f:0} km/h");
        yield return new WaitForEndOfFrame();
        Ver("tren fuera otra vez", Vis("rueda_i") && Vis("rueda_f") && Vis("pata_f") && Mathf.Abs(Tren("rueda_i") - g0) < .05f && Mathf.Abs(Tren("pata_f") - p0) < .01f, $"rueda {Tren("rueda_i"):0.00}");
        // --- modo vertical ---
        Avion.Vertical = true; var q0 = Pos("fuselaje"); S.Add("espacio"); lim = t.TiempoSim + 4; while (av.Recogido < .45f && t.TiempoSim < lim) yield return new WaitForFixedUpdate();
        // Foto de cerca con el tiempo parado: el tren a medio recoger
        Time.timeScale = 0; con.enabled = ui.enabled = false; var cp = Pos("fuselaje"); c.position = cp + new Vector3(6, -1.2f, 6); c.rotation = Quaternion.LookRotation(cp - c.position); yield return new WaitForEndOfFrame();
        float medio = Tren("rueda_i"); Ver("tren a medio camino", medio > g0 + .2f && medio < -.2f && Vis("rueda_i"), $"rueda {medio:0.00}"); yield return Foto("avion_medio"); con.enabled = ui.enabled = true; Time.timeScale = 1;
        yield return Seg(2.2f); S.Clear(); yield return Seg(1); y1 = Y(); yield return Seg(1.5f); var q1 = Pos("fuselaje") - q0; q1.y = 0;
        Ver("vertical: sube recto y flota", y1 > 15 && Mathf.Abs(Y() - y1) < .3f && Up().y > .99f && q1.magnitude < 1.5f && av.Recogido == 1, $"altura {Y():0.0}, se desvió {q1.magnitude:0.0} m");
        yield return Foto("avion_flota");
        S.Add("adelante"); yield return Seg(3); Ver("vertical: W avanza", Vh() > 35 && Mathf.Abs(Y() - y1) < 1.5f, $"{Vh() * 3.6f:0} km/h, altura {Y():0.0}"); S.Clear();
        Avion.Vertical = false; yield return Seg(2.5f); Ver("de vertical a normal sin caerse", Vh() > 20 && Mathf.Abs(Y() - y1) < 2, $"{Vh() * 3.6f:0} km/h, altura {Y():0.0}");
        Avion.Vertical = true; yield return Seg(4.5f); Ver("de normal a vertical frena y flota", Vh() < 3 && Mathf.Abs(Y() - y1) < 2, $"{Vh() * 3.6f:0} km/h, altura {Y():0.0}");
        S.Add("bajar"); lim = t.TiempoSim + 14; while (av.EnVuelo && t.TiempoSim < lim) yield return new WaitForFixedUpdate(); vt = R().linearVelocity.y; S.Clear(); yield return Seg(1.5f);
        Ver("vertical: aterriza sobre las ruedas", !av.EnVuelo && av.Recogido == 0 && Mathf.Abs(Y() - y0) < .08f && Up().y > .998f && vt > -4, $"tocó a {vt:0.0} m/s, altura {Y():0.00}");
        // Borde del mundo, y parar con el tren recogido
        S.Add("espacio"); yield return Seg(2); S.Clear(); Avion.Vertical = false; S.Add("espacio"); foreach (var b in av.cuerpos) b.position += new Vector3(0, 0, 2600) - new Vector3(0, 0, R().position.z); yield return Seg(6);
        float r = new Vector2(Pos("fuselaje").x, Pos("fuselaje").z).magnitude; Ver("da la vuelta en el borde", r < 2950 && av.Recogido == 1, $"a {r:0} m del centro");
        S.Clear(); t.Detener(); bool capas = t.piezas.Values.All(x => x.GetComponentsInChildren<Collider>().All(q => q.excludeLayers == 0));
        Ver("vuelve al diseño", Mathf.Abs(Y() - y0) < .001f && !Entrada.Avion && Vis("rueda_i") && Vis("pata_f") && capas && (Pos("rueda_i") - t.piezas["rueda_i"].d.pos.V()).magnitude < .001f, "");
    }

    void Cerrar()
    {
        log.WriteLine(fallos == 0 ? "TODO BIEN" : fallos + " FALLOS");
        log.Close();
        Application.Quit(fallos == 0 ? 0 : 1);
    }
}
