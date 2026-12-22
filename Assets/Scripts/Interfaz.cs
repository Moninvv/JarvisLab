using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Idioma;

/// Paneles del laboratorio (IMGUI: sin prefabs ni dependencias).
public class Interfaz : MonoBehaviour
{
    public Jarvis jarvis;
    public bool Escribiendo { get; private set; }
    public bool SobreUI { get; private set; }

    const float Alto = 900;
    string entrada = "", claveTmp = "", guardarComo = "";
    public bool ajustes; [NonSerialized] public bool inventos; bool ayuda = true;
    Vector2 scPal, scProp, scChat, scInv;
    int vistos;
    GUIStyle panel, titulo, texto, boton, activo, campo, pie, yo, el, celda, celdaActiva;
    readonly Rect[] zonas = new Rect[7];

    void Awake() { gameObject.AddComponent<Fotos>(); }

    // ---------- Jarvis a la vista o cerrado ----------
    static bool? visible;
    /// Solo para la autoprueba: no toca la preferencia guardada.
    public static bool? JarvisForzado;
    public static bool JarvisVisible => JarvisForzado ?? (visible ??= PlayerPrefs.GetInt("jarvis", 1) == 1);

    /// Cerrado se calla y deja de escuchar, pero termina lo que tenga a medias.
    public void VerJarvis(bool si)
    {
        if (si == JarvisVisible) return;
        if (JarvisForzado != null) JarvisForzado = si;
        else { visible = si; PlayerPrefs.SetInt("jarvis", si ? 1 : 0); PlayerPrefs.Save(); }
        scChat.y = float.MaxValue; GUIUtility.keyboardControl = 0;
        if (si) return;
        jarvis.voz.Callar(); if (jarvis.voz.Escuchando) jarvis.voz.Alternar();
    }

    static Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); t.hideFlags = HideFlags.HideAndDontSave; return t; }

    void Estilos()
    {
        if (panel != null) return;
        var cian = new Color(.45f, .92f, 1f); var claro = new Color(.86f, .94f, .98f);
        panel = new GUIStyle { normal = { background = Tex(new Color(.02f, .06f, .09f, .88f)) }, padding = new RectOffset(12, 12, 10, 10) };
        texto = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, normal = { textColor = claro } };
        titulo = new GUIStyle(texto) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = cian } };
        pie = new GUIStyle(texto) { fontSize = 13, normal = { textColor = new Color(.62f, .76f, .84f) } };
        yo = new GUIStyle(texto) { normal = { textColor = new Color(1, .82f, .5f) } };
        el = new GUIStyle(texto);
        boton = new GUIStyle(GUI.skin.button) { fontSize = 14, padding = new RectOffset(8, 8, 5, 5) };
        Fondo(boton, new Color(.08f, .2f, .27f, 1), new Color(.12f, .32f, .42f, 1), claro);
        activo = new GUIStyle(boton) { fontStyle = FontStyle.Bold };
        Fondo(activo, new Color(.3f, .85f, 1f, 1), new Color(.5f, .92f, 1f, 1), new Color(.01f, .08f, .12f));
        celda = new GUIStyle(texto) { fontSize = 12, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
        celdaActiva = new GUIStyle(celda) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(.01f, .08f, .12f) } };
        campo = new GUIStyle(GUI.skin.textField) { fontSize = 15, padding = new RectOffset(8, 8, 6, 6) };
        Fondo(campo, new Color(.03f, .11f, .15f, 1), new Color(.05f, .16f, .21f, 1), Color.white);
    }

    static void Fondo(GUIStyle s, Color n, Color h, Color t)
    {
        var a = Tex(n); var b = Tex(h);
        s.normal.background = a; s.hover.background = s.active.background = s.focused.background = b;
        s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = t;
        s.border = new RectOffset(0, 0, 0, 0);
    }

    bool B(string t, bool on = false, params GUILayoutOption[] o) => GUILayout.Button(t, on ? activo : boton, o);

    /// Botones con foto y nombre, en filas.
    void Cuadricula(IEnumerable<string> ids, int columnas, float ancho, float alto, Func<string, Texture> foto, Func<string, bool> on, Action<string> clic)
    {
        var l = ids.ToList();
        for (int i = 0; i < l.Count; i += columnas)
        {
            GUILayout.BeginHorizontal();
            foreach (var x in l.Skip(i).Take(columnas))
            {
                var r = GUILayoutUtility.GetRect(ancho, alto, boton, GUILayout.Width(ancho), GUILayout.Height(alto));
                if (GUI.Button(r, GUIContent.none, on(x) ? activo : boton)) clic(x);
                if (Event.current.type != EventType.Repaint) continue;
                float lado = Mathf.Min(ancho - 8, alto - 34); var f = new Rect(r.center.x - lado / 2, r.y + 3, lado, lado);
                var t = foto(x); if (t) GUI.DrawTexture(f, t);
                GUI.Label(new Rect(r.x + 1, f.yMax, ancho - 2, r.yMax - f.yMax), N(x), on(x) ? celdaActiva : celda);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
    }

    void Zona(int i, Rect r, Action f)
    {
        zonas[i] = r;
        GUILayout.BeginArea(r, panel);
        f();
        GUILayout.EndArea();
    }

    void OnGUI()
    {
        Estilos();
        float k = Screen.height / Alto;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        float W = Screen.width / k;
        var ev = Event.current;
        bool enter = ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter);
        string foco = GUI.GetNameOfFocusedControl();
        if (enter && foco == "chat") { Enviar(); ev.Use(); }
        else if (enter && GUIUtility.keyboardControl == 0) { VerJarvis(true); enfocar = true; ev.Use(); }
        // Tab cambia de herramienta; que IMGUI no lo use para saltar al chat.
        if (ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Tab || ev.character == '\t')) ev.Use();
        if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) GUIUtility.keyboardControl = 0;

        for (int i = 0; i < zonas.Length; i++) zonas[i] = Rect.zero;
        var con = Constructor.I; var t = Taller.I;

        Zona(0, new Rect(W / 2 - 330, 10, 660, 50), () =>
        {
            GUILayout.BeginHorizontal();
            if (B(t.Simulando ? L("Detener (F)", "Stop (F)") : L("Simular (F)", "Simulate (F)"), t.Simulando, GUILayout.Width(120))) { if (t.Simulando) t.Detener(); else t.Simular(); }
            GUILayout.Label(L("Gravedad", "Gravity"), pie, GUILayout.Width(66));
            foreach (var g in new[] { (L("Tierra", "Earth"), 9.81f), (L("Luna", "Moon"), 1.62f), (L("Marte", "Mars"), 3.72f), (L("Cero", "Zero"), 0f) })
                if (B(g.Item1, Mathf.Approximately(-Physics.gravity.y, g.Item2))) Acciones.Gravedad(g.Item2);
            GUILayout.FlexibleSpace();
            if (B(L("Inventos", "Inventions"), inventos)) { inventos = !inventos; ajustes = false; guardarComo = t.nombre; }
            if (B(L("Ajustes", "Settings"), ajustes)) { ajustes = !ajustes; inventos = false; }
            GUILayout.EndHorizontal();
        });

        if (!t.Simulando)
        {
            { float a = Mathf.Clamp(W / 2 - 350, 240, 300); Zona(1, new Rect(10, 10, a, JarvisVisible ? 560 : Alto - 75), () => Paleta(con, a)); }
            if (con.Varias) Zona(2, new Rect(W - 290, 10, 280, 310), () => PanelGrupo(con));
            else if (con.Seleccion) Zona(2, new Rect(W - 290, 10, 280, 560), () => Propiedades(con, t));
        }
        if (!t.Simulando && con.Seleccion && con.modo == Constructor.Modo.Seleccionar && !ajustes && !inventos)
            Zona(6, new Rect(W / 2 - 250, 66, 500, 48), () => Herramienta(con.gizmo));
        if (t.Simulando && !ajustes && !inventos) Zona(6, new Rect(W / 2 - (Entrada.Avion ? 440 : 330), 66, Entrada.Avion ? 880 : 660, 48), () => BarraCamara(con));
        if (JarvisVisible) Zona(3, new Rect(10, Alto - 310, 470, 300), Chat);
        else
        {
            zonas[3] = new Rect(10, Alto - 50, jarvis.Ocupado ? 300 : 110, 38);
            if (GUI.Button(zonas[3], jarvis.Ocupado ? "Jarvis: " + Puntos(jarvis.Estado) : "Jarvis", boton)) VerJarvis(true);
        }
        if (enfocar && JarvisVisible) { GUI.FocusControl("chat"); if (ev.type == EventType.Repaint) enfocar = false; }
        if (ajustes) Zona(4, new Rect(W / 2 - 230, 70, 460, 350), Ajustes);
        if (!inventos) { porBorrar = null; verPapelera = false; }
        if (inventos) Zona(4, new Rect(W / 2 - 330, 70, 660, 510), () => Inventos(t));
        if (ayuda) Zona(5, new Rect(W - 410, Alto - 285, 400, 275), Ayuda);
        else { zonas[5] = new Rect(W - 90, Alto - 45, 80, 32); if (GUI.Button(zonas[5], L("Ayuda", "Help"), boton)) ayuda = true; }

        if (con.Aviso != "") GUI.Label(new Rect(W / 2 - 300, Alto - 72, 600, 50), con.Aviso, new GUIStyle(titulo) { alignment = TextAnchor.MiddleCenter });

        if (con.Recuadro is Rect q && ev.type == EventType.Repaint)
        {
            var z = new Rect(q.x / k, (Screen.height - q.yMax) / k, q.width / k, q.height / k);
            if (!relleno) { relleno = Tex(new Color(.3f, .85f, 1, .16f)); borde = Tex(new Color(.45f, .92f, 1)); }
            GUI.DrawTexture(z, relleno);
            GUI.DrawTexture(new Rect(z.x, z.y, z.width, 1.5f), borde); GUI.DrawTexture(new Rect(z.x, z.yMax - 1.5f, z.width, 1.5f), borde);
            GUI.DrawTexture(new Rect(z.x, z.y, 1.5f, z.height), borde); GUI.DrawTexture(new Rect(z.xMax - 1.5f, z.y, 1.5f, z.height), borde);
        }

        // Clic fuera de los paneles: el teclado vuelve al laboratorio.
        if (ev.type == EventType.MouseDown && !zonas.Any(z => z.Contains(ev.mousePosition))) GUIUtility.keyboardControl = 0;
        if (ev.type == EventType.Repaint)
        {
            Escribiendo = GUIUtility.keyboardControl != 0 && GUI.GetNameOfFocusedControl() != "";
            var m = Entrada.Raton(); var p = new Vector2(m.x / k, (Screen.height - m.y) / k);
            SobreUI = zonas.Any(z => z.Contains(p));
        }
    }

    Texture2D relleno, borde;
    bool enfocar;
    static string Puntos(string s) => s + new string('.', 1 + (int)(Time.unscaledTime * 2) % 3);

    void PanelGrupo(Constructor con)
    {
        GUI.enabled = !jarvis.Ocupado;
        GUILayout.Label(con.Grupo.Count + L(" PIEZAS ELEGIDAS", " PIECES SELECTED"), titulo);
        GUILayout.Label($"{con.Grupo.Where(p => p).Sum(p => p.Masa):0.#} kg" + L(" en total", " in total"), pie);
        GUILayout.Space(6);
        if (B(L("Copiar", "Copy") + " (Ctrl+C)")) con.Copiar();
        if (B(L("Cortar", "Cut") + " (Ctrl+X)")) con.Cortar();
        if (con.HayCopia && B(L("Pegar", "Paste") + " (Ctrl+V)")) con.Pegar(null);
        if (B(L("Duplicar", "Duplicate") + " (Ctrl+D)")) con.Duplicar();
        if (B(L("Borrar (Supr)", "Delete (Del)"))) con.BorrarElegidas();
        GUILayout.Space(6);
        if (B(L("Quitar selección (Esc)", "Clear selection (Esc)"))) con.Elegir(null);
        GUI.enabled = true;
    }

    void Herramienta(Gizmo g)
    {
        GUILayout.BeginHorizontal();
        if (B(L("Mover", "Move"), g.tipo == Gizmo.Tipo.Mover)) g.tipo = Gizmo.Tipo.Mover;
        if (B(L("Girar", "Rotate"), g.tipo == Gizmo.Tipo.Girar)) g.tipo = Gizmo.Tipo.Girar;
        if (B(L("Tamaño", "Size"), g.tipo == Gizmo.Tipo.Tamano)) g.tipo = Gizmo.Tipo.Tamano;
        GUILayout.Label("(Tab)", pie, GUILayout.Width(40));
        GUILayout.FlexibleSpace();
        if (Constructor.I.Varias) GUILayout.Label(L($"Afecta a: las {Constructor.I.Grupo.Count} elegidas", $"Applies to: all {Constructor.I.Grupo.Count} selected"), pie, GUILayout.Width(200));
        else if (B(g.Todo ? L("Afecta a: todo lo unido", "Applies to: all joined") : L("Afecta a: solo esta pieza", "Applies to: this piece"), false, GUILayout.Width(200))) g.Todo = !g.Todo;
        GUILayout.EndHorizontal();
    }

    void BarraCamara(Constructor con)
    {
        GUILayout.BeginHorizontal();
        if (B(con.Fija ? L("Cámara fija: sí (X)", "Follow camera: on (X)") : L("Cámara fija: no (X)", "Follow camera: off (X)"), con.Fija, GUILayout.Width(165))) con.AlternarFija();
        if (Entrada.Avion && B(L("Vuelo: ", "Flight: ") + $"{Avion.NombreModo} (R)", Avion.Vertical, GUILayout.Width(155))) con.CambiarVuelo();
        GUILayout.Space(8);
        GUILayout.Label(Entrada.Avion ? Avion.Vertical ? L("Espacio: subir · Q: bajar · W/S: avanzar y retroceder · A/D: girar", "Space: up · Q: down · W/S: forward and back · A/D: turn") : L("Espacio: motor · S: subir · W: bajar · A/D: girar · Q: frenar", "Space: engine · S: climb · W: dive · A/D: turn · Q: brake") : con.Fija ? L("Botón derecho: girar · Rueda: alejar · Mayús + derecho: mover · C: centrar", "Right button: orbit · Wheel: zoom · Shift + right: pan · C: center") : L("Actívala para que la cámara se mueva con tu invento", "Turn it on so the camera moves with your invention"), new GUIStyle(pie) { wordWrap = false, alignment = TextAnchor.MiddleLeft }, GUILayout.Height(26));
        GUILayout.EndHorizontal();
    }

    void Paleta(Constructor con, float ancho)
    {
        GUILayout.Label(L("HERRAMIENTAS", "TOOLS"), titulo);
        if (B(L("1  Mover", "1  Move"), con.modo == Constructor.Modo.Seleccionar)) con.modo = Constructor.Modo.Seleccionar;
        if (B(L("2  Colocar pieza", "2  Place a piece"), con.modo == Constructor.Modo.Colocar)) con.modo = Constructor.Modo.Colocar;
        if (B(L("3  Conectar", "3  Connect"), con.modo == Constructor.Modo.Conectar)) con.modo = Constructor.Modo.Conectar;
        GUILayout.Space(8);
        float hueco = Mathf.Floor((ancho - 24 - 18) / 3) - 4;
        scPal = GUILayout.BeginScrollView(scPal, false, true, GUIStyle.none, GUI.skin.verticalScrollbar);
        if (con.modo == Constructor.Modo.Conectar)
        {
            GUILayout.Label(L("TIPO DE UNIÓN", "JOINT TYPE"), titulo);
            Cuadricula(Catalogo.TiposConexion, 3, hueco, hueco + 26, Fotos.DeUnion, x => con.tipoConexion == x, x => con.tipoConexion = x);
            GUILayout.Label(Descripcion(con.tipoConexion), texto);
            GUILayout.Label(L("Clic en el soporte y luego en la pieza que se mueve.", "Click the support, then the piece that moves."), pie);
        }
        else
        {
            foreach (var g in Catalogo.Grupos)
            {
                GUILayout.Label(L(g.es, g.en).ToUpper(), titulo);
                Cuadricula(g.tipos, 3, hueco, hueco + 26, Fotos.DePieza, x => con.modo == Constructor.Modo.Colocar && con.tipoPieza == x, x => { con.tipoPieza = x; con.modo = Constructor.Modo.Colocar; });
            }
        }
        GUILayout.EndScrollView();
        if (con.modo == Constructor.Modo.Colocar && Descripcion(con.tipoPieza) is var uso && uso != "") GUILayout.Label(uso, pie);
        if (con.modo == Constructor.Modo.Colocar && B(con.unirAlColocar ? L("Unir al colocar: sí", "Join when placing: yes") : L("Unir al colocar: no", "Join when placing: no"), con.unirAlColocar)) con.unirAlColocar = !con.unirAlColocar;
    }

    string Ciclo(string nombre, string valor, string[] lista)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(nombre, pie, GUILayout.Width(70));
        int i = Array.IndexOf(lista, valor);
        if (B("<", false, GUILayout.Width(26))) i = (i - 1 + lista.Length) % lista.Length;
        GUILayout.Label(i < 0 ? "-" : N(lista[i]), new GUIStyle(texto) { alignment = TextAnchor.MiddleCenter });
        if (B(">", false, GUILayout.Width(26))) i = (i + 1) % lista.Length;
        GUILayout.EndHorizontal();
        return i < 0 ? valor : lista[i];
    }

    /// Ajuste multiplicativo: sirve igual para 0,1 que para 10000.
    float Numero(string nombre, float v, float inicial, string unidad = "")
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(nombre, pie, GUILayout.Width(70));
        if (B("-", false, GUILayout.Width(26))) v = v == 0 ? 0 : v / 1.25f;
        GUILayout.Label((Mathf.Abs(v) >= 100 ? v.ToString("0") : v.ToString("0.##")) + unidad, new GUIStyle(texto) { alignment = TextAnchor.MiddleCenter });
        if (B("+", false, GUILayout.Width(26))) v = v == 0 ? inicial : v * 1.25f;
        GUILayout.EndHorizontal();
        return v;
    }

    float Medida(string nombre, float v)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(nombre, pie, GUILayout.Width(70));
        if (B("-", false, GUILayout.Width(26))) v = Mathf.Max(.05f, v - (v <= .2f ? .05f : .1f));
        GUILayout.Label(v.ToString("0.00") + " m", new GUIStyle(texto) { alignment = TextAnchor.MiddleCenter });
        if (B("+", false, GUILayout.Width(26))) v += .1f;
        GUILayout.EndHorizontal();
        return v;
    }

    void Propiedades(Constructor con, Taller t)
    {
        var p = con.Seleccion;
        GUI.enabled = !jarvis.Ocupado;
        GUILayout.Label(Id(p.d.id).ToUpper(), titulo);
        GUILayout.Label($"{N(p.d.tipo)} · {p.Masa:0.#} kg", pie);
        scProp = GUILayout.BeginScrollView(scProp);
        var n = Vec.Clonar(p.d);
        GUI.changed = false;
        n.tam[0] = Medida(L("Ancho", "Width"), n.tam[0]); n.tam[1] = Medida(L("Alto", "Height"), n.tam[1]); n.tam[2] = Medida(L("Fondo", "Depth"), n.tam[2]);
        n.material = Ciclo("Material", n.material, Catalogo.Materiales.Keys.ToArray());
        n.color = Ciclo("Color", n.color ?? "propio", Catalogo.NombresColor.Prepend("propio").ToArray());
        if (n.color == "propio") n.color = null;
        if (B(n.anclada ? L("Anclada al mundo", "Fixed to the world") : L("Suelta", "Loose"), n.anclada)) n.anclada = !n.anclada;
        if (Catalogo.EsActivo(n.tipo))
        {
            n.potencia = Numero(L("Potencia", "Power"), n.potencia, 100, n.tipo == "trampolin" || n.tipo == "cinta" || n.tipo == "canon" ? " m/s" : "");
            n.control = Ciclo("Control", n.control, Catalogo.Controles);
        }
        if (GUI.changed) { t.Recordar(); float antes = t.Limites(t.Conjunto(p.d.id)).min.y; p.d = n; p.Rehacer(); t.SacarDelSuelo(n.id, antes); con.Elegir(p); }

        GUILayout.Space(8);
        GUILayout.Label(L("UNIONES", "JOINTS"), titulo);
        ConexionDatos quitar = null;
        foreach (var c in t.conexiones.Where(c => c.a == p.d.id || c.b == p.d.id).ToList())
        {
            GUI.changed = false;
            var antes = t.Exportar();
            GUILayout.Label(L("con ", "with ") + Id(c.a == p.d.id ? c.b : c.a), texto);
            c.tipo = Ciclo(L("Tipo", "Type"), c.tipo, Catalogo.TiposConexion);
            if (c.tipo == "motor" || c.tipo == "piston")
            {
                c.velocidad = Numero(L("Velocidad", "Speed"), c.velocidad, 60, c.tipo == "motor" ? " rpm" : " /min");
                if (B(L("Invertir sentido", "Reverse direction"))) c.velocidad = -c.velocidad;
                c.control = Ciclo("Control", c.control, Catalogo.Controles);
            }
            if ((c.tipo == "motor" || c.tipo == "bisagra") && B(L("Dirección: ", "Steering: ") + (c.giro == 0 ? "no" : $"{c.giro:0}°"), c.giro != 0)) c.giro = c.giro == 0 ? 30 : 0;
            if (c.tipo == "piston") c.recorrido = Numero(L("Recorrido", "Travel"), c.recorrido, .5f, " m");
            if (c.tipo == "motor" || c.tipo == "piston" || c.tipo == "resorte") c.fuerza = Numero(L("Fuerza", "Strength"), c.fuerza, 100, c.tipo == "motor" ? " N·m" : c.tipo == "piston" ? " N" : " N/m");
            c.resistencia = Numero(L("Rotura", "Breaks at"), c.resistencia, 1000, c.resistencia == 0 ? L(" (nunca)", " (never)") : " N");
            if (c.resistencia > 0 && B(L("Irrompible", "Unbreakable"))) c.resistencia = 0;
            if (B(L("Quitar unión", "Remove joint"))) quitar = c;
            if (GUI.changed) t.Recordar(antes);
            GUILayout.Space(6);
        }
        if (quitar != null) t.conexiones.Remove(quitar);
        GUILayout.EndScrollView();
        GUI.enabled = true;
    }

    void Enviar()
    {
        var s = entrada; entrada = "";
        jarvis.Pedir(s);
    }

    void Chat()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("J.A.R.V.I.S.", titulo);
        GUILayout.FlexibleSpace();
        string est = jarvis.voz.Escuchando ? L("Escuchando...", "Listening...") : jarvis.Ocupado ? Puntos(jarvis.Estado) : jarvis.TieneClave ? L("Claude listo", "Claude ready") : L("Modo básico", "Basic mode");
        GUILayout.Label(est, new GUIStyle(pie) { wordWrap = false });
        if (jarvis.Ocupado && B(L("Cancelar", "Cancel"))) jarvis.Cancelar();
        if (B(L("Cerrar", "Close"))) VerJarvis(false);
        GUILayout.EndHorizontal();
        if (vistos != jarvis.chat.Count) { vistos = jarvis.chat.Count; scChat.y = float.MaxValue; }
        scChat = GUILayout.BeginScrollView(scChat, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        foreach (var m in jarvis.chat.Skip(Mathf.Max(0, jarvis.chat.Count - 60)).ToList())
            GUILayout.Label((m.quien == "TÚ" ? L("Tú: ", "You: ") : "") + m.texto, m.quien == "TÚ" ? yo : el, GUILayout.Width(425));
        GUILayout.EndScrollView();
        GUILayout.BeginHorizontal();
        GUI.SetNextControlName("chat");
        entrada = GUILayout.TextField(entrada, 2000, campo, GUILayout.Width(300));
        if (B(L("Enviar", "Send"))) Enviar();
        if (B(L("Voz (V)", "Voice (V)"), jarvis.voz.Escuchando)) jarvis.voz.Alternar();
        GUILayout.EndHorizontal();
    }

    void Ajustes()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("IDIOMA / LANGUAGE", titulo, GUILayout.Width(180));
        if (B("Español", !Ingles)) CambiarIdioma(false);
        if (B("English", Ingles)) CambiarIdioma(true);
        GUILayout.EndHorizontal();
        GUILayout.Space(8);
        GUILayout.Label(L("CEREBRO DE JARVIS", "JARVIS'S BRAIN"), titulo);
        GUILayout.Label(jarvis.TieneClave
            ? L("Conectado a Claude. Cada petición envía tu mensaje y el estado del taller a la API de Anthropic, y consume saldo de tu cuenta.", "Connected to Claude. Each request sends your message and the state of the workshop to the Anthropic API, and uses credit from your account.")
            : L("Pega tu clave de API de Claude (platform.claude.com). Se queda en memoria hasta cerrar el juego. Para no repetirlo, define la variable de entorno ANTHROPIC_API_KEY.", "Paste your Claude API key (platform.claude.com). It stays in memory until you close the game. To avoid repeating this, set the ANTHROPIC_API_KEY environment variable."), texto);
        GUILayout.BeginHorizontal();
        GUI.SetNextControlName("clave");
        claveTmp = GUILayout.PasswordField(claveTmp, '*', 300, campo, GUILayout.Width(330));
        if (B(L("Usar", "Use"))) { jarvis.PonerClave(claveTmp); claveTmp = ""; GUIUtility.keyboardControl = 0; }
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        GUILayout.Label(L("Modelo", "Model"), pie, GUILayout.Width(60));
        GUI.enabled = !jarvis.Ocupado;
        for (int i = 0; i < Jarvis.Modelos.Length; i++) if (B(L(Jarvis.Modelos[i].nombre, Jarvis.Modelos[i].ingles), jarvis.Modelo == i)) jarvis.Modelo = i;
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.Space(8);
        if (B(jarvis.voz.Activa ? L("Voz de Jarvis: activada", "Jarvis's voice: on") : L("Voz de Jarvis: silenciada", "Jarvis's voice: off"), jarvis.voz.Activa)) { jarvis.voz.Activa = !jarvis.voz.Activa; PlayerPrefs.SetInt("voz", jarvis.voz.Activa ? 1 : 0); PlayerPrefs.Save(); if (!jarvis.voz.Activa) jarvis.voz.Callar(); }
        if (B(Vehiculo.Arcade ? L("Conducción: arcade (ágil)", "Driving: arcade (nimble)") : L("Conducción: realista", "Driving: realistic"), Vehiculo.Arcade)) { Vehiculo.Arcade = !Vehiculo.Arcade; if (Taller.I.Simulando) { Taller.I.Detener(); Taller.I.Simular(); } }
        if (B(JarvisVisible ? L("Panel de Jarvis: abierto", "Jarvis panel: open") : L("Panel de Jarvis: cerrado", "Jarvis panel: closed"), JarvisVisible)) VerJarvis(!JarvisVisible);
        if (B(L("Salir del laboratorio", "Quit the lab"))) Application.Quit();
    }

    void CambiarIdioma(bool ingles)
    {
        if (ingles == Ingles) return;
        Idioma.Ingles = ingles; Constructor.I.Avisar("");
        jarvis.Decir(L("Hecho. A partir de ahora, en español.", "Done. English from now on."));
    }

    string porBorrar; [NonSerialized] public bool verPapelera;

    void Intentar(Action f, string fallo)
    {
        try { f(); } catch (Exception e) { Debug.LogWarning(e); Constructor.I.Avisar(fallo); }
    }

    /// Fila de confirmación: devuelve lo que haya que hacer, o null.
    Action Confirmar(string pregunta, string si, Action f)
    {
        Action r = null;
        GUILayout.Label(pregunta, texto, GUILayout.Width(210));
        if (B(si, true, GUILayout.Width(100))) r = () => { porBorrar = null; f(); };
        if (B("No", false, GUILayout.Width(80))) r = () => porBorrar = null;
        return r;
    }

    Action ListaPapelera()
    {
        Action hacer = null; var con = Constructor.I;
        GUILayout.Label(L("PAPELERA", "TRASH"), titulo);
        var l = Taller.EnPapelera();
        if (l.Count == 0) GUILayout.Label(L("Está vacía.", "It is empty."), pie);
        foreach (var n in l)
        {
            GUILayout.BeginHorizontal();
            if (porBorrar == n)
                hacer = Confirmar(L($"¿Eliminar «{n}» para siempre?", $"Delete “{n}” forever?"), L("Sí, eliminar", "Yes, delete"), () => Intentar(() => { Taller.Eliminar(n); con.Avisar(L($"«{n}» eliminado para siempre", $"“{n}” deleted forever")); }, L("No se pudo eliminar ", "Could not delete ") + n)) ?? hacer;
            else
            {
                GUILayout.Label(n, texto, GUILayout.Width(205));
                if (B(L("Recuperar", "Restore"), false, GUILayout.Width(95))) hacer = () => Intentar(() => { var r = Taller.Recuperar(n); con.Avisar(L($"«{r}» está otra vez en tus inventos", $"“{r}” is back in your inventions")); }, L("No se pudo recuperar ", "Could not restore ") + n);
                if (B(L("Eliminar", "Delete"), false, GUILayout.Width(85))) hacer = () => porBorrar = n;
            }
            GUILayout.EndHorizontal();
        }
        return hacer;
    }

    void Inventos(Taller t)
    {
        Action hacer = null;   // al final: cambiar la lista a mitad de dibujo descuadra IMGUI
        GUILayout.BeginHorizontal();
        GUI.SetNextControlName("nombre");
        guardarComo = GUILayout.TextField(guardarComo, 60, campo, GUILayout.Width(500));
        if (B(L("Guardar", "Save")) && guardarComo.Trim() != "") { guardarComo = t.Guardar(guardarComo.Trim()); Constructor.I.Avisar(L($"Guardado como «{guardarComo}»", $"Saved as “{guardarComo}”")); }
        GUILayout.EndHorizontal();
        GUI.enabled = !jarvis.Ocupado;
        scInv = GUILayout.BeginScrollView(scInv);
        if (verPapelera) hacer = ListaPapelera(); else hacer = ListaInventos(t);
        GUILayout.EndScrollView();
        GUILayout.BeginHorizontal();
        if (!verPapelera && B(L("Vaciar el taller", "Empty the workshop"), false, GUILayout.Width(312))) t.Limpiar();
        int hay = Taller.EnPapelera().Count;
        if (B(verPapelera ? L("Volver a tus inventos", "Back to your inventions") : L("Papelera", "Trash") + (hay > 0 ? $" ({hay})" : ""), verPapelera)) hacer = () => { verPapelera = !verPapelera; porBorrar = null; };
        GUILayout.EndHorizontal();
        GUI.enabled = true;
        hacer?.Invoke();
    }

    Action ListaInventos(Taller t)
    {
        Action hacer = null; var con = Constructor.I;
        GUILayout.Label(L("TUS INVENTOS", "YOUR INVENTIONS"), titulo);
        var l = Taller.Guardados();
        if (l.Count == 0) GUILayout.Label(L("Aún no hay ninguno guardado.", "Nothing saved yet."), pie);
        foreach (var n in l)
        {
            GUILayout.BeginHorizontal();
            var hueco = GUILayoutUtility.GetRect(46, 46, GUILayout.Width(46), GUILayout.Height(46));
            if (Event.current.type == EventType.Repaint && Fotos.DeInvento(n) is Texture foto && foto) GUI.DrawTexture(hueco, foto);
            if (porBorrar == n)
                hacer = Confirmar(L($"¿Borrar «{n}»?", $"Delete “{n}”?"), L("Sí, borrar", "Yes, delete"), () => Intentar(() => { t.BorrarGuardado(n); con.Avisar(L($"«{n}» está en la papelera", $"“{n}” is in the trash")); }, L("No se pudo borrar ", "Could not delete ") + n)) ?? hacer;
            else
            {
                if (B(n, false, GUILayout.Width(450), GUILayout.Height(46))) { if (t.Cargar(n)) { guardarComo = t.nombre; con.Encuadrar(t.Recientes); } else con.Avisar(L("No se pudo abrir ", "Could not open ") + n); }
                if (B(L("Borrar", "Delete"), false, GUILayout.Width(90), GUILayout.Height(46))) hacer = () => porBorrar = n;
            }
            GUILayout.EndHorizontal();
        }
        foreach (var g in Plantillas.Grupos)
        {
            GUILayout.Label(L("EJEMPLOS ", "EXAMPLES ") + L(g.es, g.en), titulo);
            Cuadricula(g.nombres, 5, 118, 128, Fotos.DeEjemplo, n => false, jarvis.Plantilla);
        }
        return hacer;
    }

    void Ayuda()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(L("CONTROLES", "CONTROLS"), titulo);
        GUILayout.FlexibleSpace();
        if (B(L("Ocultar", "Hide"))) ayuda = false;
        GUILayout.EndHorizontal();
        GUILayout.Label(L("WASD: moverte    Q/E: bajar y subir    C: centrar\nRueda pulsada: girar la vista    Rueda: acercar    Mayús + rueda pulsada: desplazar\nFlechas de colores: mover, girar, tamaño (Tab cambia)\nArrastrar desde un hueco: elegir varias    Ctrl+clic: sumar o quitar\nCtrl+C, X, V: copiar, cortar, pegar    Ctrl+A: todo\nCtrl+D: duplicar    Supr: borrar    Ctrl+Z: deshacer\nCtrl al arrastrar: sin saltos\nF: simular; ahí, el botón derecho gira la vista, WASD o flechas y Espacio manejan tu invento y el ratón agarra piezas. C: seguir al coche. X: cámara fija al invento\nEnter: hablar con Jarvis    V: dictar",
            "WASD: move around    Q/E: down and up    C: center\nHold wheel: orbit the view    Wheel: zoom    Shift + hold wheel: pan\nColored arrows: move, rotate, size (Tab switches)\nDrag from an empty spot: select several    Ctrl+click: add or remove\nCtrl+C, X, V: copy, cut, paste    Ctrl+A: all\nCtrl+D: duplicate    Del: delete    Ctrl+Z: undo\nCtrl while dragging: no snapping\nF: simulate; there, the right button orbits the view, WASD or arrows and Space drive your invention, and the mouse grabs pieces. C: follow the car. X: lock the camera to the invention\nEnter: talk to Jarvis    V: dictate"), pie);
    }
}
