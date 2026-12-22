using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Grupos 10 a 18: piezas y fotos, vehículos, aeronaves, máquinas, juegos, e idioma e interfaz.
public partial class Prueba
{
    // Hoja de contactos: todas las fotos en una captura.
    List<(string n, Func<Texture> t)> hoja; int columnas;
    void OnGUI()
    {
        if (hoja == null) return;
        GUI.depth = -10; GUI.color = new Color(.08f, .2f, .27f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        float w = Screen.width / (float)columnas, h = Screen.height / Mathf.Ceil(hoja.Count / (float)columnas), l = Mathf.Min(w, h - 16);
        for (int i = 0; i < hoja.Count; i++)
        {
            var r = new Rect(i % columnas * w, i / columnas * h, l, l); var t = hoja[i].t(); if (t) GUI.DrawTexture(r, t);
            GUI.Label(new Rect(r.x, r.yMax - 4, w, 20), hoja[i].n);
        }
    }

    IEnumerator Hoja(string nombre, IEnumerable<string> ids, Func<string, Texture> foto, int col)
    {
        hoja = ids.Select(x => (x, (Func<Texture>)(() => foto(x)))).ToList(); columnas = col;
        yield return null; yield return null; int n = 0; float peor = 0, t0 = Time.realtimeSinceStartup;
        while (Fotos.Pendientes > 0 && n++ < 600) { float a = Time.realtimeSinceStartup; yield return null; peor = Mathf.Max(peor, Time.realtimeSinceStartup - a); }
        yield return Foto(nombre);
        Ver("fotos: " + nombre, Fotos.Pendientes == 0 && hoja.All(x => x.t() && x.t() != Texture2D.blackTexture), $"{hoja.Count} en {Time.realtimeSinceStartup - t0:0.0} s, fotograma más largo {peor * 1000:0} ms");
        hoja = null;
    }

    static IEnumerator Seg(float s) { float f = Taller.I.TiempoSim + s; while (Taller.I.TiempoSim < f) yield return new WaitForFixedUpdate(); }
    static Transform Tr(string id) => Taller.I.piezas[id].transform;
    static float Rumbo(string id) => Mathf.DeltaAngle(0, Tr(id).eulerAngles.y);

    IEnumerator Preparar(string n, bool foto = true)
    {
        Taller.I.Limpiar(); FindAnyObjectByType<Jarvis>().Pedir("hazme un " + n); Constructor.I.Elegir(null);
        yield return new WaitForSeconds(foto ? .9f : .1f);
        if (foto) yield return Foto(n + "_a");
    }

    /// Quieto un rato no se mueve; luego se simula con teclas, midiendo a cada paso.
    IEnumerator Usar(string n, float seg, string teclas, Action paso, Action fin)
    {
        yield return Preparar(n, false);
        Taller.I.Simular(); foreach (var k in teclas.Split(' ')) if (k != "") Entrada.Simuladas.Add(k);
        float hasta = seg; while (Taller.I.TiempoSim < hasta) { yield return new WaitForFixedUpdate(); paso?.Invoke(); }
        fin(); yield return Foto(n + "_b");
        Entrada.Simuladas.Clear(); Taller.I.Detener(); yield return null;
    }

    IEnumerator Conducir(string n, string ch, float metros)
    {
        var S = Entrada.Simuladas; yield return Preparar(n); var p0 = Pos(ch);
        Taller.I.Simular(); yield return Seg(1); var d = Pos(ch) - p0; float up = Tr(ch).up.y;
        Ver(n + " quieto", d.magnitude < .15f && up > .995f && Taller.I.Rotas == 0, $"se movió {d}, up.y {up:0.000}");
        S.Add("adelante"); yield return Seg(2); d = Pos(ch) - p0; up = Tr(ch).up.y;
        Ver(n + " avanza", d.z > metros && Mathf.Abs(d.x) < 1.5f && up > .95f, $"{d}, up.y {up:0.00}, {Taller.I.piezas[ch].cuerpo.linearVelocity.magnitude * 3.6f:0} km/h");
        S.Add("derecha"); float min = 1, f = Taller.I.TiempoSim + 1.2f; while (Taller.I.TiempoSim < f) { yield return new WaitForFixedUpdate(); min = Mathf.Min(min, Tr(ch).up.y); }
        Ver(n + " gira sin volcar", Rumbo(ch) > 45 && min > .9f, $"{Rumbo(ch):0}°, up.y mínimo {min:0.00}");
        yield return Foto(n + "_b"); S.Clear(); Taller.I.Detener(); yield return null;
    }

    IEnumerator Avioneta(string n)
    {
        var S = Entrada.Simuladas; var t = Taller.I; yield return Preparar(n); var p0 = Pos("fuselaje"); Avion.Vertical = false;
        t.Simular(); yield return Seg(1); var av = t.Vehiculos.FirstOrDefault() as Avion; var d = Pos("fuselaje") - p0;
        Ver(n + " quieto en el suelo", av != null && d.magnitude < .12f && Tr("fuselaje").up.magnitude > 0, d.ToString()); if (av == null) yield break;
        S.Add("espacio"); yield return Seg(2); S.Add("atras"); yield return Seg(1.6f); S.Remove("atras"); yield return Seg(1.5f); float y1 = Pos("fuselaje").y; yield return Seg(.8f);
        Ver(n + " despega y se nivela", y1 > 10 && Mathf.Abs(Pos("fuselaje").y - y1) < 1 && av.EnVuelo, $"altura {y1:0.0} -> {Pos("fuselaje").y:0.0}, {av.chasis.linearVelocity.magnitude * 3.6f:0} km/h, tren {av.Recogido:0.0}");
        yield return Foto(n + "_b");
        S.Add("derecha"); yield return Seg(1.5f); Ver(n + " vira", new Vector2(av.chasis.linearVelocity.x, av.chasis.linearVelocity.z).normalized.x > .5f, av.chasis.linearVelocity.ToString()); S.Clear();
        t.Detener(); yield return null;
    }

    int Movidas(string prefijo, float m) => Taller.I.piezas.Values.Count(p => p.d.id.StartsWith(prefijo) && (p.transform.position - p.d.pos.V()).magnitude > m);

    IEnumerator Mas(Taller t, Jarvis j)
    {
        var S = Entrada.Simuladas; Vehiculo.Forzado = true; var ui = FindAnyObjectByType<Interfaz>();
        if (grupo == 10)
        {
            yield return Hoja("hoja_piezas", Catalogo.Tipos, Fotos.DePieza, 10);
            yield return Hoja("hoja_ejemplos", Plantillas.Nombres, Fotos.DeEjemplo, 8);
            yield return Hoja("hoja_uniones", Catalogo.TiposConexion, Fotos.DeUnion, 6);
            // Cada pieza, suelta en el suelo: bien apoyada y quieta
            t.Limpiar(); var inv = new InventoDatos(); int k = 0;
            foreach (var x in Catalogo.Tipos)
            {
                var p = Catalogo.Nueva(x); p.id = x; p.anclada = false; if (Catalogo.EsActivo(x)) p.control = "apagado";
                p.pos = new[] { (k % 9 - 4) * 5f, 0, (k / 9 - 3) * 5f }; inv.piezas.Add(p); k++;
            }
            t.Agregar(inv, Vector3.zero, new List<string>());
            foreach (var p in t.piezas.Values) { p.d.pos[1] -= p.Limites().min.y; p.transform.position = p.d.pos.V(); }
            Constructor.I.Encuadrar(null); yield return new WaitForSeconds(1.5f); yield return Foto("todas_a");
            t.Simular(); yield return Seg(3); yield return Foto("todas_b");
            var mal = t.piezas.Values.Where(p => p.Limites().min.y < -.03f || (p.transform.position - p.d.pos.V()).magnitude > (p.d.tipo == "bandera" || p.d.tipo == "muneco" || p.d.tipo == "diana" ? 3 : .35f)).Select(p => p.d.id + " " + (p.transform.position - p.d.pos.V())).ToList();
            Ver("todas las piezas se apoyan bien", mal.Count == 0, string.Join("; ", mal));
            t.Detener();
            var sin = Catalogo.Tipos.Concat(Catalogo.Materiales.Keys).Concat(Catalogo.NombresColor).Concat(Catalogo.TiposConexion).Concat(Catalogo.Controles).Concat(Plantillas.Nombres).Where(x => !Idioma.Tiene(x)).ToList();
            Ver("todo tiene nombre en los dos idiomas", sin.Count == 0, string.Join(", ", sin));
            // Tamaño y peso: al doble pesa ocho veces más y sigue en el suelo
            foreach (var x in new[] { "piramide", "tubo", "silla", "arco" })
            {
                float m = t.piezas[x].Masa; t.Escalar(new HashSet<string> { x }, t.piezas[x].transform.position, 2);
                Ver("agrandar " + x, Mathf.Abs(t.piezas[x].Masa / m - 8) < .2f, $"x{t.piezas[x].Masa / m:0.0}");
            }
        }
        if (grupo == 11)
        {
            yield return Conducir("camion", "chasis", 12); yield return Conducir("monster", "chasis", 12); yield return Conducir("carreras", "chasis", 20); yield return Conducir("buggy", "chasis", 15);
            yield return Conducir("tanque", "casco", 10); yield return Conducir("robot", "base", 12);
        }
        if (grupo == 12)
        {
            int balas = 0; yield return Usar("tanque", 1.5f, "espacio", () => balas = Mathf.Max(balas, FindObjectsByType<Rigidbody>().Count(r => r.name == "bala")), () => Ver("tanque dispara", balas >= 2 && Tr("casco").up.y > .98f && (Pos("casco") - t.piezas["casco"].d.pos.V()).magnitude < 1.5f, $"{balas} balas, retrocede {Pos("casco") - t.piezas["casco"].d.pos.V()}"));
            Ver("las balas desaparecen al parar", !FindObjectsByType<Rigidbody>().Any(r => r.name == "bala"), "");
            yield return Preparar("montacargas"); t.Simular(); yield return Seg(1); var c0 = Pos("carga"); var q0 = Pos("chasis"); S.Add("espacio"); yield return Seg(4);
            Ver("montacargas sube la carga", Pos("carga").y > c0.y + 1.2f && Tr("chasis").up.y > .99f && (q0 - t.piezas["chasis"].d.pos.V()).magnitude < .2f, $"{c0.y:0.00} -> {Pos("carga").y:0.00}, chasis {q0}"); yield return Foto("montacargas_b");
            S.Add("adelante"); yield return Seg(1.5f); Ver("montacargas la lleva", Pos("chasis").z > 5 && Vector3.Distance(Pos("carga"), Pos("chasis")) < 4, $"chasis {Pos("chasis")}, carga {Pos("carga")}"); S.Clear(); t.Detener(); yield return null;
            float alto = 0; bool aro = false; float zmax = 0;
            yield return Usar("salto", 4.5f, "adelante", () => { var p = Pos("chasis"); alto = Mathf.Max(alto, p.y); zmax = Mathf.Max(zmax, p.z); if (p.z > 24 && p.z < 26) aro = p.y > 1.5f && p.y < 6.5f && Mathf.Abs(p.x) < 2.5f; }, () => Ver("salto por el aro", aro && alto > 2.5f && zmax > 40, $"altura {alto:0.0}, por el aro {aro}, llega a z={zmax:0}, up.y {Tr("chasis").up.y:0.00}"));
            yield return Avioneta("avioneta"); yield return Avioneta("nave");
        }
        if (grupo == 13)
        {
            foreach (var (n, ch, m) in new[] { ("helicoptero", "fuselaje", 6f), ("ovni", "disco", 5f), ("aerodeslizador", "casco", 7f) })
            {
                yield return Preparar(n); t.Simular(); yield return Seg(2); var p1 = Pos(ch); float up = n == "helicoptero" ? 1 : Tr(ch).up.y;
                Ver(n + " estable", new Vector2(p1.x - t.piezas[ch].d.pos[0], p1.z - t.piezas[ch].d.pos[2]).magnitude < .4f && up > .98f, $"{p1}, up.y {up:0.000}");
                if (n != "aerodeslizador") { S.Add("espacio"); yield return Seg(2); Ver(n + " sube", Pos(ch).y > p1.y + 3, $"{p1.y:0.0} -> {Pos(ch).y:0.0}"); }
                S.Add("adelante"); yield return Seg(2.5f); var p2 = Pos(ch); Ver(n + " avanza", p2.z - p1.z > m && Mathf.Abs(p2.x - p1.x) < 2, (p2 - p1).ToString()); yield return Foto(n + "_b");
                var en = Camera.main.WorldToViewportPoint(Pos(ch)); Ver(n + ": la cámara lo sigue", en.z > 3 && en.z < 35 && Mathf.Abs(en.x - .5f) < .2f && Mathf.Abs(en.y - .5f) < .35f, en.ToString());
                var f0 = Tr(ch).right; S.Remove("adelante"); S.Add("derecha"); yield return Seg(1.5f); float g = Vector3.SignedAngle(f0, Tr(ch).right, Vector3.up); Ver(n + " gira a la derecha", g > 25, $"{g:0}°"); S.Clear();
                t.Detener(); yield return null;
            }
            yield return Preparar("aerostatico"); t.Simular(); yield return Seg(2); float y0 = Pos("cesta").y; Ver("globo posado", Mathf.Abs(y0 - .75f) < .15f && Tr("cesta").up.y > .97f && Pos("globo").y > 6, $"cesta {y0:0.00}, up.y {Tr("cesta").up.y:0.00}, globo {Pos("globo").y:0.0}"); S.Add("espacio"); yield return Seg(5); Ver("globo sube", Pos("cesta").y > 5 && Tr("cesta").up.y > .9f, $"cesta {Pos("cesta").y:0.0}, up.y {Tr("cesta").up.y:0.00}"); yield return Foto("aerostatico_b");
            S.Clear(); float v0 = t.piezas["cesta"].cuerpo.linearVelocity.y; yield return Seg(3); float v = t.piezas["cesta"].cuerpo.linearVelocity.y; Ver("globo pierde fuerza al soltar", v < v0 - 3 && v > v0 - 9, $"{v0:0.0} -> {v:0.0} m/s"); t.Detener();
        }
        if (grupo == 14)
        {
            yield return Preparar("grua"); t.Simular(); yield return Seg(.5f); S.Add("espacio"); yield return Seg(2); float y = Pos("chatarra0").y; Ver("grúa: el imán levanta la caja", y > .7f, $"y={y:0.00}"); S.Add("derecha"); yield return Seg(4); Ver("grúa: gira con la caja", Mathf.Abs(Rumbo("brazo")) > 40 && Pos("chatarra0").y > .6f && Vector3.Distance(Pos("chatarra0"), Pos("iman")) < 2, $"{Rumbo("brazo"):0}°, caja {Pos("chatarra0")}, imán {Pos("iman")}"); yield return Foto("grua_b"); S.Clear(); t.Detener();
            yield return Preparar("ascensor"); yield return Usar("ascensor", 7, "espacio", null, () => Ver("ascensor sube al pasajero", Pos("plataforma").y > 4.8f && Pos("pasajero").y > 5.5f && Tr("pasajero").up.y > .95f, $"plataforma {Pos("plataforma").y:0.00}, pasajero {Pos("pasajero")}"));
            yield return Preparar("noria"); yield return Usar("noria", 6, "", null, () => { var cs = t.piezas.Values.Where(p => p.d.id.StartsWith("cabina")).ToList(); float g = Quaternion.Angle(Quaternion.Euler(t.piezas["eje"].d.rot.V()), Tr("eje").rotation); Ver("noria gira con cabinas derechas", g > 100 && cs.Min(c => c.transform.up.y) > .9f && t.Rotas == 0, $"{g:0}°, up.y mínimo {cs.Min(c => c.transform.up.y):0.00}"); });
            yield return Preparar("carrusel"); yield return Usar("carrusel", 5, "", null, () => Ver("carrusel gira con el niño", Mathf.Abs(Rumbo("plataforma")) > 20 && new Vector2(Pos("nino").x, Pos("nino").z).magnitude < 2.7f && Pos("nino").y > .5f, $"{Rumbo("plataforma"):0}°, niño {Pos("nino")}"));
        }
        if (grupo == 17)
        {
            yield return Preparar("molino"); float gm = 0; Vector3 u0 = Vector3.zero; yield return Usar("molino", 3, "", () => { var u = Tr("palo0").up; if (u0 != Vector3.zero) gm += Vector3.Angle(u0, u); u0 = u; }, () => Ver("molino gira", gm > 100, $"{gm:0}°"));
            yield return Preparar("engranajes"); float g0 = 0, g2 = 0; Vector3 a0 = Vector3.zero, a2 = a0; yield return Usar("engranajes", 5, "", () => { var x = Tr("rueda0").right; var z = Tr("rueda2").right; if (a0 != Vector3.zero) { g0 += Vector3.SignedAngle(a0, x, Vector3.forward); g2 += Vector3.SignedAngle(a2, z, Vector3.forward); } a0 = x; a2 = z; }, () => Ver("engranajes encajan", Mathf.Abs(g0) > 200 && Mathf.Abs(g0 - g2) < 25, $"el primero {g0:0}°, el tercero {g2:0}°"));
            yield return Preparar("fabrica"); yield return Usar("fabrica", 14, "", null, () => { var cs = new[] { "caja1", "caja2", "caja3", "barril1", "cono1" }; Ver("fábrica: todo sigue en las cintas", cs.All(c => Pos(c).y > .7f), string.Join(" ", cs.Select(c => c + Pos(c)))); });
        }
        if (grupo == 15)
        {
            yield return Preparar("castillo"); t.Simular(); yield return Seg(2); int solas = Movidas("", .2f); Ver("castillo aguanta en pie", solas == 0, solas + " piezas movidas"); S.Add("espacio"); yield return Seg(5); int rotas = Movidas("torre", .5f) + Movidas("muro", .5f); Ver("castillo se derriba", rotas >= 3, rotas + " bloques"); yield return Foto("castillo_b"); S.Clear(); t.Detener();
            yield return Preparar("demolicion"); yield return Usar("demolicion", 4, "", null, () => Ver("la bola derriba el muro", Movidas("ladrillo", .5f) >= 6, Movidas("ladrillo", .5f) + " ladrillos"));
            yield return Preparar("dinamita"); yield return Usar("dinamita", .3f, "espacio", null, () => Ver("dinamita explota", Movidas("barril", .5f) >= 5, Movidas("barril", .5f) + " barriles"));
            Ver("la dinamita vuelve al diseño", Tr("tnt").GetComponentsInChildren<Renderer>().All(r => r.enabled) && Tr("tnt").GetComponentsInChildren<Collider>().All(c => c.excludeLayers == 0), "");
            yield return Preparar("bolos"); yield return Usar("bolos", 7, "", null, () => { int n = t.piezas.Values.Count(p => p.d.id.StartsWith("bolo") && p.transform.up.y < .8f); Ver("bolos caen", n >= 5, n + " de 10, bola " + Pos("bola")); });
        }
        if (grupo == 18)
        {
            yield return Preparar("canicas"); yield return Usar("canicas", 12, "", null, () => { var ys = t.piezas.Values.Where(p => p.d.id.StartsWith("canica")).Select(p => p.transform.position.y).ToList(); Ver("canicas llegan abajo", ys.All(q => q < .6f), string.Join(" ", ys.Select(q => q.ToString("0.0")))); });
            var maxs = new Dictionary<string, float>(); void Max(params string[] ids) { foreach (var id in ids) maxs[id] = Mathf.Max(maxs.TryGetValue(id, out var q) ? q : 0, Pos(id).y); }
            yield return Preparar("trampolines"); yield return Usar("trampolines", 5, "", () => { if (t.TiempoSim > 1.5f) Max("pelota", "acrobata", "caja"); }, () => Ver("trampolines lanzan", maxs["pelota"] > 2.4f && maxs["acrobata"] > 3 && maxs["caja"] > 4, string.Join(" ", maxs.Select(q => $"{q.Key} {q.Value:0.0}"))));
            maxs.Clear(); yield return Preparar("balancin"); yield return Usar("balancin", 3, "", () => Max("valiente"), () => Ver("balancín lanza al valiente", maxs["valiente"] > 4, $"altura {maxs["valiente"]:0.0}"));
            yield return Preparar("columpio"); float z = -9; yield return Usar("columpio", 3, "", () => z = Mathf.Max(z, Pos("asiento").z), () => Ver("columpio se mece", z > .9f && t.Rotas == 0 && Tr("asiento").up.y > .5f, $"llega a z={z:0.00}"));
            yield return Preparar("casa"); yield return Usar("casa", 3, "", null, () => Ver("casa en pie", Movidas("", .15f) == 0, Movidas("", .15f) + " movidas"));
        }
        if (grupo == 16) yield return Interfaces(t, j, ui);
        Vehiculo.Forzado = null;
    }

    IEnumerator Interfaces(Taller t, Jarvis j, Interfaz ui)
    {
        var con = Constructor.I; IEnumerator Listas() { yield return null; yield return null; while (Fotos.Pendientes > 0) yield return null; yield return null; }
        // Órdenes en los dos idiomas, esté el juego en el que esté
        foreach (bool en in new[] { false, true })
        {
            Idioma.Forzado = en; string l = en ? "en" : "es";
            foreach (var (frase, id) in new[] { ("make me a car", "coche"), ("hazme un carro", "coche"), ("build a ferris wheel", "noria"), ("quiero un globo aerostático", "aerostatico"), ("give me a wrecking ball", "demolicion"), ("un helicóptero", "helicoptero"), ("create a monster truck", "monster"), ("haz unos bolos", "bolos") })
            {
                t.Limpiar(); j.Pedir(frase); Ver($"pedir ({l}): {frase}", t.piezas.Count == Plantillas.Crear(id).piezas.Count && j.chat.Last().texto.StartsWith(en ? "Ready: " : "Listo: "), t.piezas.Count + " piezas, " + j.chat.Last().texto);
            }
            foreach (var (frase, n, tipo, color, mat) in new[] { ("add 3 red metal spheres", 3, "esfera", "rojo", "metal"), ("pon dos cajas azules de madera", 2, "caja", "azul", "madera"), ("place five off-road wheels", 5, "todoterreno", null, "goma"), ("pon una escalera", 1, "escalera", null, null), ("make a glass pyramid", 1, "piramide", "dorado", "cristal") })
            {
                t.Limpiar(); j.Pedir(frase); Ver($"piezas ({l}): {frase}", t.piezas.Count == n && t.piezas.Values.All(p => p.d.tipo == tipo && (color == null || p.d.color == color) && (mat == null || p.d.material == mat)), string.Join(" ", t.piezas.Values.Select(p => $"{p.d.tipo}/{p.d.color}/{p.d.material}")));
            }
            j.Pedir(en ? "moon gravity" : "set gravity to mars"); Ver($"gravedad ({l})", Mathf.Approximately(-Physics.gravity.y, en ? 1.62f : 3.72f), j.chat.Last().texto); Acciones.Gravedad(9.81f);
            j.Pedir("simulate"); bool sim = t.Simulando; j.Pedir("stop"); Ver($"simular y parar ({l})", sim && !t.Simulando, j.chat.Last().texto);
            j.Pedir(en ? "help" : "ayuda");

            // Todos los paneles, para mirarlos
            t.Limpiar(); j.Pedir("coche"); con.modo = Constructor.Modo.Colocar; con.tipoPieza = "helice"; con.Elegir(null); yield return new WaitForSeconds(1); yield return Listas(); yield return Foto("ui_piezas_" + l);
            con.modo = Constructor.Modo.Conectar; yield return Listas(); yield return Foto("ui_uniones_" + l);
            con.modo = Constructor.Modo.Seleccionar; con.Elegir(t.piezas["rueda_if"]); ui.ajustes = true; yield return Listas(); yield return Foto("ui_ajustes_" + l); ui.ajustes = false;
            ui.inventos = true; con.Elegir(null); yield return Listas(); yield return Foto("ui_inventos_" + l); ui.verPapelera = true; yield return Listas(); yield return Foto("ui_papelera_" + l); ui.inventos = false;
            con.ElegirVarias(t.piezas.Values.Take(3)); yield return Foto("ui_varias_" + l); con.Elegir(null);
            ui.VerJarvis(false); yield return null; j.Pedir("F-35"); yield return new WaitForSeconds(.5f); con.modo = Constructor.Modo.Colocar; yield return Listas(); yield return Foto("ui_cerrado_" + l);
            Ver($"Jarvis cerrado ({l})", !Interfaz.JarvisVisible && con.Aviso == Plantillas.Pista("F-35"), con.Aviso);
            t.Simular(); yield return new WaitForSeconds(.5f); yield return Foto("ui_vuelo_" + l); t.Detener(); ui.VerJarvis(true); con.modo = Constructor.Modo.Seleccionar;
            Ver($"Jarvis abierto ({l})", Interfaz.JarvisVisible, "");
        }
        Idioma.Forzado = true; var partes = Plantillas.Nombres.SelectMany(n => Plantillas.Crear(n).piezas.Select(p => p.id)).Distinct().Where(x => Idioma.Id(x) == x && x != "robot" && x != "base" && x != "motor" && x != "panel" && x != "torso" && x != "rotor" && x != "sensor").ToList();
        Ver("partes de los ejemplos en inglés", partes.Count == 0 && Idioma.Id("rueda_if") == "wheel LF" && Idioma.Id("rueda0i") == "wheel 0 L" && Idioma.Id("cubo_2") == "cube 2" && Idioma.Id("pared_t") == "wall B" && Idioma.Id("Mi pieza") == "Mi pieza", string.Join(" ", partes));
        // Claude recibe el idioma, y las claves internas no cambian
        t.Limpiar(); j.PonerClave("clave-no-valida"); string sis = null; j.Simulador = q => { sis = (string)q["system"]; return Newtonsoft.Json.Linq.JObject.Parse(@"{""stop_reason"":""end_turn"",""content"":[{""type"":""text"",""text"":""Done.""}]}"); };
        j.Pedir("something unusual"); while (j.Ocupado) yield return null; bool ing = sis.Contains("responde siempre en inglés"); Idioma.Forzado = false; j.Pedir("algo raro"); while (j.Ocupado) yield return null;
        Ver("Claude recibe el idioma", ing && !sis.Contains("responde siempre en inglés") && Catalogo.Tipos.All(x => sis.Contains(x)), "faltan en las instrucciones: " + string.Join(", ", Catalogo.Tipos.Where(x => !sis.Contains(x)))); j.Simulador = null; j.PonerClave(null);
        // Voz inglesa si el juego está en inglés; al volver, la de siempre
        AudioListener.volume = 0; j.voz.Activa = true;
        foreach (bool en in new[] { true, false })
        {
            Idioma.Forzado = en; j.voz.Decir(en ? "Good day. All systems are online." : "Buenas. Todos los sistemas están en línea."); float lim = Time.time + 12; while (!j.voz.Hablando && Time.time < lim) yield return null;
            Ver(en ? "voz en inglés" : "voz en español", j.voz.Hablando && j.voz.Duracion > 1, $"{j.voz.Nombre}, {j.voz.Duracion:0.0} s"); j.voz.Callar(); yield return new WaitForSeconds(.3f);
        }
        j.voz.Activa = false;
    }
}
