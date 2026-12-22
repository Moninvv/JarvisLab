using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Idioma;

/// Cámara libre y herramientas de construcción con ratón.
public class Constructor : MonoBehaviour
{
    public static Constructor I { get; private set; }

    public enum Modo { Seleccionar, Colocar, Conectar }
    public Modo modo = Modo.Seleccionar;
    public string tipoPieza = "cubo", tipoConexion = "motor";
    public bool unirAlColocar = true;
    public Pieza Seleccion { get; private set; }
    public Pieza Origen { get; private set; }      // primera pieza al conectar
    public string Aviso = "";
    float avisoHasta;

    public Gizmo gizmo;
    Camera cam;
    Interfaz ui;
    float giroX = 25, giroY = -35;
    Vector3 destino; bool viajando;
    Pieza fantasma; PiezaDatos fantasmaDatos;
    float giroFantasma;
    Material matLinea;
    readonly List<LineRenderer> lineas = new List<LineRenderer>();

    bool arrastrando, movido; Vector3 ultimo; Plane plano; Vector3 acumulado;
    SpringJoint mano; float distMano; LineRenderer rayo;

    void Awake()
    {
        I = this;
        cam = Camera.main;
        ui = GetComponent<Interfaz>();
        gizmo = gameObject.AddComponent<Gizmo>();
        camaraFija = new CamaraFija(cam);
        Fija = PlayerPrefs.GetInt("camara_fija", 0) == 1;
        matLinea = Resources.Load<Material>("Linea");
        cam.transform.SetPositionAndRotation(new Vector3(6, 5, -8), Quaternion.Euler(giroX, giroY, 0));
        rayo = Linea(new Color(.3f, .9f, 1f), .03f);
        rayo.enabled = false;
    }

    LineRenderer Linea(Color c, float ancho)
    {
        var l = new GameObject("linea").AddComponent<LineRenderer>();
        l.transform.SetParent(transform, false);
        l.sharedMaterial = matLinea; l.startWidth = l.endWidth = ancho; l.startColor = l.endColor = c;
        return l;
    }

    public void Avisar(string s) { Aviso = s; avisoHasta = Time.unscaledTime + 4; }

    // ---------- selección ----------
    readonly List<Pieza> grupo = new List<Pieza>();
    /// Todas las piezas elegidas; Seleccion es la principal.
    public IReadOnlyList<Pieza> Grupo => grupo;
    public bool Varias => grupo.Count > 1;
    /// Elegidas a propósito una a una (recuadro o Ctrl+clic): las órdenes afectan a esas y no a lo que tengan unido.
    public bool Exacta { get; set; }
    public HashSet<string> IdsGrupo => new HashSet<string>(grupo.Select(p => p.d.id));

    public void Elegir(Pieza p) { ElegirVarias(p ? new[] { p } : new Pieza[0]); Exacta = false; }

    public void ElegirVarias(IEnumerable<Pieza> piezas)
    {
        var nuevas = piezas.Where(p => p).Distinct().ToList();
        foreach (var p in grupo) if (p && !nuevas.Contains(p)) p.Pintar(Color.black);
        grupo.Clear(); grupo.AddRange(nuevas);
        if (!grupo.Contains(Seleccion)) Seleccion = grupo.LastOrDefault();
        Exacta = true;
        Repintar();
    }

    public void Repintar() { foreach (var p in grupo) if (p) p.Pintar(new Color(.05f, .35f, .45f)); }

    /// Quita de la selección lo que ya no existe (deshacer, borrar, cargar).
    void Depurar()
    {
        var t = Taller.I;
        grupo.RemoveAll(p => !p || !t.piezas.TryGetValue(p.d.id, out var q) || q != p);
        if (!Seleccion || !grupo.Contains(Seleccion)) Seleccion = grupo.LastOrDefault();
    }

    // ---------- copiar, pegar, borrar ----------
    InventoDatos portapapeles; Bounds caja;
    public bool HayCopia => portapapeles != null;
    static string Piezas(int n, string es, string en) => L(n == 1 ? "1 pieza " + es : $"{n} piezas {es}s", n == 1 ? "1 piece " + en : $"{n} pieces {en}");

    public HashSet<string> Copiar()
    {
        if (!Seleccion) return null;
        var t = Taller.I; var ids = gizmo.Ids(Seleccion);
        portapapeles = Recortar(ids); caja = t.Limites(ids);
        Avisar(Piezas(ids.Count, "copiada", "copied") + L(": Ctrl+V para pegar", ": Ctrl+V to paste"));
        return ids;
    }

    static InventoDatos Recortar(HashSet<string> ids)
    {
        var inv = Taller.I.Exportar();
        inv.piezas.RemoveAll(p => !ids.Contains(p.id));
        inv.conexiones.RemoveAll(c => !ids.Contains(c.a) || !ids.Contains(c.b));
        return inv;
    }

    public void Cortar()
    {
        var ids = Copiar();
        if (ids == null) return;
        Quitar(ids); Avisar(Piezas(ids.Count, "cortada", "cut") + L(": Ctrl+V para pegar", ": Ctrl+V to paste"));
    }

    public void BorrarElegidas()
    {
        if (!Seleccion) return;
        var ids = IdsGrupo; Quitar(ids);
        Avisar(Piezas(ids.Count, "borrada", "deleted") + L(": Ctrl+Z para deshacer", ": Ctrl+Z to undo"));
    }

    void Quitar(HashSet<string> ids)
    {
        Taller.I.Recordar(); Elegir(null);
        foreach (var id in ids) Taller.I.Borrar(id);
    }

    /// Pega centrado donde apunta el ratón (o al lado del original si no apunta al suelo).
    public void Pegar(Vector2? raton)
    {
        if (portapapeles == null) { Avisar(L("No hay nada copiado", "Nothing copied yet")); return; }
        var mover = Vector3.right * (Mathf.Ceil(caja.size.x) + .5f);
        if (raton.HasValue)
        {
            var r = cam.ScreenPointToRay(raton.Value);
            if (new Plane(Vector3.up, 0).Raycast(r, out var d) && d < 200)
            {
                var q = r.GetPoint(d) - caja.center;
                mover = new Vector3(Paso(q.x, .1f), 0, Paso(q.z, .1f));
            }
        }
        Poner(portapapeles, caja, mover);
    }

    public void Duplicar()
    {
        if (!Seleccion) return;
        var ids = gizmo.Ids(Seleccion); var b = Taller.I.Limites(ids);
        Poner(Recortar(ids), b, Vector3.right * (Mathf.Ceil(b.size.x) + .5f));
    }

    void Poner(InventoDatos inv, Bounds b, Vector3 mover)
    {
        var t = Taller.I;
        if (t.piezas.Count + inv.piezas.Count > 600) { Avisar(L("No cabe: el límite es de 600 piezas", "It does not fit: the limit is 600 pieces")); return; }
        // Si el sitio está ocupado se corre hacia un lado: dos piezas encajadas saldrían disparadas al simular.
        var otras = t.piezas.Values.Select(p => p.Limites()).ToList();
        b.center += mover; b.Expand(-.02f);
        for (int i = 0; i < 400 && otras.Any(o => o.Intersects(b)); i++) { b.center += Vector3.right * .5f; mover.x += .5f; }
        t.Recordar();
        var nuevos = t.Agregar(inv, mover, new List<string>());
        modo = Modo.Seleccionar;
        ElegirVarias(nuevos.Select(id => t.piezas[id]));
        Avisar(Piezas(nuevos.Count, "añadida", "added"));
    }

    /// Lleva la cámara a ver esas piezas (todas si ids es null).
    public void Encuadrar(ICollection<string> ids)
    {
        if (Taller.I.piezas.Count == 0 || ids != null && ids.Count == 0) return;
        var b = Taller.I.Limites(ids);
        giroX = 22; giroY = -35;
        float dist = Mathf.Clamp(b.extents.magnitude * 2.6f, 4, 150);
        destino = b.center - Quaternion.Euler(giroX, giroY, 0) * Vector3.forward * dist;
        destino.y = Mathf.Max(destino.y, .5f);
        viajando = true;
    }

    void Update()
    {
        if (Time.unscaledTime > avisoHasta) Aviso = "";
        bool escribiendo = ui.Escribiendo, sobreUI = ui.SobreUI;
        Entrada.TecladoLibre = !escribiendo;
        Entrada.Wasd = conducible && Taller.I.Simulando;
        LeerRueda(sobreUI);
        Camara(escribiendo, sobreUI);
        if (!escribiendo && !gizmo.Arrastrando) Atajos();
        var t = Taller.I;
        Depurar();
        if (Origen && !t.piezas.ContainsValue(Origen)) Origen = null;

        bool ocupado = gizmo.Paso(Seleccion, modo == Modo.Seleccionar && !t.Simulando && !ui.jarvis.Ocupado && !enRecuadro, sobreUI);
        if (t.Simulando || modo != Modo.Seleccionar) enRecuadro = false;
        if (modo != Modo.Colocar || t.Simulando || sobreUI) QuitarFantasma();
        if (t.Simulando) { arrastrando = false; Origen = null; Agarrar(sobreUI); }
        else
        {
            Soltar();
            if (modo == Modo.Colocar) { if (!sobreUI) Colocar(); }
            else if (modo == Modo.Conectar) { if (!sobreUI) Conectar(); }
            else if (ocupado && !arrastrando) tocada = null;
            else Raton(Input.GetMouseButtonDown(0) && !sobreUI, Input.GetMouseButton(0), Input.mousePosition, Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl), Input.GetKey(KeyCode.LeftShift));
        }
        DibujarConexiones();
    }

    // ---------- cámara como en Blender ----------
    // Rueda pulsada: girar alrededor. Con Mayús: desplazar. Con Ctrl, o girando la rueda: acercar y alejar.
    bool medio, medioAntes; Vector2 medioEn, tiron; Vector3 pivote; float zoomPendiente;
    static bool Mayus => Entrada.Tecla(KeyCode.LeftShift) || Entrada.Tecla(KeyCode.RightShift);
    static bool Control => Entrada.Tecla(KeyCode.LeftControl) || Entrada.Tecla(KeyCode.RightControl);
    /// Metros que mide, a un metro de la cámara, un píxel de pantalla.
    float MetrosPorPixel => 2 * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) / Screen.height;
    static float GradosPorPixel => 200f / Screen.height;

    void LeerRueda(bool sobreUI)
    {
        bool ahora = Entrada.Boton(2) || Taller.I.Simulando && Entrada.Boton(1);   // al simular, el botón derecho hace de rueda
        var p = Entrada.Raton();
        bool empieza = ahora && !medioAntes && !sobreUI;
        if (empieza) { medio = true; medioEn = p; pivote = Pivote(40); }
        if (!ahora) medio = false;
        medioAntes = ahora;
        tiron = medio ? p - medioEn : Vector2.zero; medioEn = p;
    }

    /// Alrededor de qué se gira: lo elegido si se ve; si no, lo que haya en el centro de la pantalla.
    Vector3 Pivote(float alcance)
    {
        var t = Taller.I; var c = cam.transform;
        if (Seleccion)
        {
            var o = t.Limites(gizmo.Ids(Seleccion)).center; var v = cam.WorldToViewportPoint(o);
            if (v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1) return o;
        }
        if (Physics.Raycast(c.position, c.forward, out var h, alcance)) return h.point;
        float d = t.piezas.Count > 0 ? Vector3.Dot(t.Limites().center - c.position, c.forward) : 0;
        return c.position + c.forward * Mathf.Clamp(d, 10, alcance);
    }

    void Orbitar(Vector2 px)
    {
        var c = cam.transform; var antes = Quaternion.Inverse(c.rotation) * (c.position - pivote);
        float x = Mathf.Clamp(Mathf.DeltaAngle(0, c.eulerAngles.x) - px.y * GradosPorPixel, -89, 89), y = c.eulerAngles.y + px.x * GradosPorPixel;
        var p = pivote + Quaternion.Euler(x, y, 0) * antes;
        if (p.y < .2f && p.y < c.position.y) { x = Mathf.DeltaAngle(0, c.eulerAngles.x); p = pivote + Quaternion.Euler(x, y, 0) * antes; }   // al tocar el suelo solo gira de lado
        giroX = x; giroY = y;
        c.SetPositionAndRotation(p, Quaternion.Euler(x, y, 0));
    }

    float Distancia => Mathf.Max(.5f, Vector3.Dot(Pivote(150) - cam.transform.position, cam.transform.forward));

    // ---------- cámara fija al invento ----------
    public CamaraFija camaraFija;
    public bool Fija { get; private set; }
    bool avisadoFija, conMano;

    public void PonerFija(bool si)
    {
        Fija = si; avisadoFija = false;
        if (si) { siguiendo = false; viajando = false; }
        else if (camaraFija.Objetivo) { camaraFija.Soltar(); SoltarCamara(); camaraLibre = false; }
    }

    public void CambiarVuelo()
    {
        Avion.Vertical = !Avion.Vertical;
        Avisar(Avion.Vertical ? L("Modo vertical: Espacio sube, Q baja, W y S avanzan", "Vertical mode: Space goes up, Q goes down, W and S move") : L("Modo normal: Espacio es el motor, S sube, W baja", "Normal mode: Space is the engine, S climbs, W dives"));
    }

    public void AlternarFija()
    {
        PonerFija(!Fija);
        PlayerPrefs.SetInt("camara_fija", Fija ? 1 : 0); PlayerPrefs.Save();
        Avisar(Fija ? L("Cámara fija: se mueve con tu invento", "Follow camera: it moves with your invention") : L("Cámara fija desactivada", "Follow camera off"));
    }

    bool PasoFija(bool escribiendo, bool sobreUI)
    {
        if (!Fija || !Taller.I.Simulando) return false;
        var f = camaraFija;
        if (!f.Objetivo)
        {
            if (!f.Enganchar(Seleccion))
            {
                if (!avisadoFija) Avisar(L("No hay nada que se mueva para seguir", "There is nothing moving to follow"));
                avisadoFija = true; return false;
            }
            viajando = false;
        }
        // Con una pieza agarrada la cámara espera: si la siguiera, la mano se alejaría con ella sin fin.
        if (mano) { conMano = true; return true; }
        if (conMano) { conMano = false; f.Continuar(); }
        var m = Vector3.zero;
        if (medio)
        {
            if (Mayus) m -= (Vector3)tiron * MetrosPorPixel;
            else if (Control) f.Zoom(tiron.y * 20 / Screen.height);
            else f.Girar(tiron.x * GradosPorPixel, tiron.y * GradosPorPixel);
        }
        if (!escribiendo && !Control)
        {
            m += Teclas() * (Mayus ? 1.6f : .6f) * Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.C)) f.Centrar();
        }
        if (m != Vector3.zero) f.Mover(m);
        if (!sobreUI && Input.mouseScrollDelta.y != 0) f.Zoom(Input.mouseScrollDelta.y);
        f.Paso(Time.unscaledDeltaTime);
        return true;
    }

    // ---------- persecución ----------
    Vehiculo volador; float tallaVolador; bool conducible, siguiendo, camaraLibre, simulaba; Vector3 posAntes; Quaternion rotAntes;

    /// Al conducir, la cámara va detrás del vehículo. Moverla a mano la suelta; C la vuelve a enganchar.
    bool Seguir(bool escribiendo, bool sobreUI)
    {
        var t = Taller.I; var c = cam.transform;
        if (t.Simulando != simulaba)
        {
            simulaba = t.Simulando; conducible = simulaba && t.Conducible; volador = simulaba && t.Vehiculos.Count == 0 ? t.Volador(out tallaVolador) : null; zoomPendiente = 0; camaraLibre = avisadoFija = conMano = false;
            if (simulaba) { posAntes = c.position; rotAntes = c.rotation; }
            else if (siguiendo || camaraFija.Enganchada) { camaraFija.Soltar(); c.SetPositionAndRotation(posAntes, rotAntes); SoltarCamara(); }
        }
        if (PasoFija(escribiendo, sobreUI)) return true;
        if (!t.Simulando || t.Vehiculos.Count == 0 && (volador == null || !volador.chasis)) { if (siguiendo) SoltarCamara(); return false; }
        // Girar la vista o alejarla sin perder el coche: pasa a cámara fija, partiendo de lo que se ve.
        if (!camaraLibre && (medio || !sobreUI && Input.mouseScrollDelta.y != 0))
        {
            camaraFija.Olvidar(); PonerFija(true);
            Avisar(L("Cámara fija activada: X para quitarla", "Follow camera on: X to turn it off"));
            return PasoFija(escribiendo, sobreUI);
        }
        bool mano = medio || !escribiendo && Teclas() != Vector3.zero;
        if (mano) { camaraLibre = true; if (siguiendo) SoltarCamara(); return false; }
        if (!escribiendo && Input.GetKeyDown(KeyCode.C)) camaraLibre = false;
        else if (camaraLibre || !siguiendo && Entrada.Valor("avance") == 0 && Entrada.Valor("giro") == 0 && Entrada.Valor("espacio") == 0 && Entrada.Valor("bajar") == 0) return false;
        if (!siguiendo) { siguiendo = true; viajando = false; }
        // Con varios, sigue al que tenga algo elegido.
        var v = t.Vehiculos.FirstOrDefault(x => Seleccion && x.cuerpos.Contains(Seleccion.cuerpo)) ?? (t.Vehiculos.Count > 0 ? t.Vehiculos[0] : volador);
        float talla = v == volador ? tallaVolador : v is Avion ? 1.7f : 1;
        var fr = v.chasis.transform.TransformDirection(v.frente); fr.y = 0;
        if (fr.sqrMagnitude < .05f) fr = Vector3.ProjectOnPlane(c.forward, Vector3.up);
        fr.Normalize();
        // Se adelanta según la velocidad para que el retraso del suavizado no deje el coche lejos.
        var vel = v.chasis.linearVelocity; float dt = Time.deltaTime, rapidez = vel.magnitude;
        var pos = v.chasis.transform.position;   // la interpolada: rb.position va a saltos de física
        var meta = pos - (fr * (7.5f + Mathf.Min(rapidez * .06f, 4)) - Vector3.up * 3.2f) * talla;
        c.position = Vector3.Lerp(c.position + vel * dt, meta, 1 - Mathf.Exp(-5 * dt));
        if (c.position.y < .5f) c.position = new Vector3(c.position.x, .5f, c.position.z);
        c.rotation = Quaternion.Slerp(c.rotation, Quaternion.LookRotation(pos + fr * 2 + Vector3.up - c.position), 1 - Mathf.Exp(-9 * dt));
        return true;
    }

    /// Desde lejos o desde lo alto se ve más lejos; si no, la niebla taparía el invento y el suelo.
    void LateUpdate()
    {
        float d = camaraFija.Enganchada ? camaraFija.DistanciaActual : 0, h = Mathf.Max(0, cam.transform.position.y - 20);
        RenderSettings.fogStartDistance = 45 + d + h * 2; RenderSettings.fogEndDistance = 160 + d * 2 + h * 6; cam.farClipPlane = 400 + d * 2 + h * 6;
    }

    void SoltarCamara()
    {
        siguiendo = false; viajando = false;
        giroX = Mathf.DeltaAngle(0, cam.transform.eulerAngles.x); giroY = cam.transform.eulerAngles.y;
    }

    /// Acerca (o aleja) en proporción a la distancia: rápido de lejos, fino de cerca.
    public void Acercar(float pasos)
    {
        viajando = false;
        zoomPendiente += pasos * Mathf.Max(.15f, Distancia * .12f);
    }

    /// WASD y Q/E para la cámara (x derecha, y arriba, z adelante). Al conducir, WASD es del invento.
    static Vector3 Teclas()
    {
        float E(KeyCode mas, KeyCode menos) => (Entrada.Tecla(mas) ? 1 : 0) - (Entrada.Tecla(menos) ? 1 : 0);
        return new Vector3(Entrada.Wasd ? 0 : E(KeyCode.D, KeyCode.A), Entrada.Avion ? 0 : E(KeyCode.E, KeyCode.Q), Entrada.Wasd ? 0 : E(KeyCode.W, KeyCode.S));
    }

    void Camara(bool escribiendo, bool sobreUI)
    {
        if (Seguir(escribiendo, sobreUI)) return;
        var c = cam.transform; float dt = Time.unscaledDeltaTime;
        if (medio)
        {
            viajando = false;
            if (Mayus) c.position -= (c.right * tiron.x + c.up * tiron.y) * MetrosPorPixel * Distancia;
            else if (Control) zoomPendiente += tiron.y * 3 / Screen.height * Distancia;
            else Orbitar(tiron);
        }
        else if (Entrada.Boton(1) && !Taller.I.Simulando)
        {
            viajando = false;
            giroY += Input.GetAxisRaw("Mouse X") * 2.2f;
            giroX = Mathf.Clamp(giroX - Input.GetAxisRaw("Mouse Y") * 2.2f, -89, 89);
        }
        c.rotation = Quaternion.Slerp(c.rotation, Quaternion.Euler(giroX, giroY, 0), 1 - Mathf.Exp(-25 * dt));
        if (!escribiendo && !Control)
        {
            // A ras de suelo, como andando; con el botón derecho pulsado, volando hacia donde se mira.
            var k = Teclas();
            if (k != Vector3.zero)
            {
                viajando = false;
                var m = (Entrada.Boton(1) && !Taller.I.Simulando ? c.rotation : Quaternion.Euler(0, giroY, 0)) * new Vector3(k.x, 0, k.z) + Vector3.up * k.y;
                c.position += m.normalized * (Mayus ? 22 : 8) * dt;
            }
        }
        if (!sobreUI && Input.mouseScrollDelta.y != 0) Acercar(Input.mouseScrollDelta.y);
        float z = zoomPendiente * (1 - Mathf.Exp(-18 * dt));
        zoomPendiente -= z; c.position += c.forward * z;
        if (viajando)
        {
            c.position = Vector3.Lerp(c.position, destino, 1 - Mathf.Exp(-5 * Time.unscaledDeltaTime));
            if ((c.position - destino).sqrMagnitude < .001f) viajando = false;
        }
        if (c.position.y < .2f) c.position = new Vector3(c.position.x, .2f, c.position.z);
    }

    void Atajos()
    {
        var t = Taller.I;
        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        if (Input.GetKeyDown(KeyCode.F)) { if (t.Simulando) t.Detener(); else t.Simular(); }
        if (Input.GetKeyDown(KeyCode.X) && !ctrl && t.Simulando) AlternarFija();
        if (Input.GetKeyDown(KeyCode.R) && !ctrl && Entrada.Avion) CambiarVuelo();
        if (Input.GetKeyDown(KeyCode.V) && !ctrl) { ui.VerJarvis(true); ui.jarvis.voz.Alternar(); }
        if (Input.GetKeyDown(KeyCode.C) && !ctrl && !(t.Simulando && (Fija || t.Vehiculos.Count > 0 || volador != null))) Encuadrar(Varias ? IdsGrupo : Seleccion ? t.Conjunto(Seleccion.d.id) : null);
        if (Input.GetKeyDown(KeyCode.Tab) && modo == Modo.Seleccionar) gizmo.tipo = (Gizmo.Tipo)(((int)gizmo.tipo + 1) % 3);
        if (Input.GetKeyDown(KeyCode.Alpha1)) modo = Modo.Seleccionar;
        if (Input.GetKeyDown(KeyCode.Alpha2)) modo = Modo.Colocar;
        if (Input.GetKeyDown(KeyCode.Alpha3)) modo = Modo.Conectar;
        if (Input.GetKeyDown(KeyCode.Escape)) { modo = Modo.Seleccionar; Origen = null; Elegir(null); }
        // Mientras Jarvis trabaja no se edita: cambiaría el invento a mitad de una prueba.
        if (t.Simulando || ui.jarvis.Ocupado) return;
        if (ctrl && Input.GetKeyDown(KeyCode.Z)) { Elegir(null); if (!t.Deshacer()) Avisar(L("Nada que deshacer", "Nothing to undo")); }
        if (ctrl && Input.GetKeyDown(KeyCode.V)) { Pegar(ui.SobreUI ? (Vector2?)null : Input.mousePosition); return; }
        if (ctrl && Input.GetKeyDown(KeyCode.A)) { modo = Modo.Seleccionar; ElegirVarias(t.piezas.Values); return; }
        if (modo == Modo.Colocar && Input.GetKeyDown(KeyCode.R)) giroFantasma += 45;
        if (!Seleccion || modo == Modo.Colocar) return;
        if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)) { BorrarElegidas(); return; }
        if (ctrl && Input.GetKeyDown(KeyCode.C)) { Copiar(); return; }
        if (ctrl && Input.GetKeyDown(KeyCode.X)) { Cortar(); return; }
        if (ctrl && Input.GetKeyDown(KeyCode.D)) { Duplicar(); return; }
        Vector3 eje = Input.GetKeyDown(KeyCode.R) ? Vector3.up : Input.GetKeyDown(KeyCode.T) ? Vector3.right : Input.GetKeyDown(KeyCode.G) ? Vector3.forward : Vector3.zero;
        if (eje != Vector3.zero)
        {
            t.Recordar();
            t.Transformar(Exacta ? IdsGrupo : t.Conjunto(Seleccion.d.id), Seleccion.transform.position, Quaternion.AngleAxis(Input.GetKey(KeyCode.LeftShift) ? 15 : 45, eje), Vector3.zero);
        }
    }

    bool Apuntar(out RaycastHit h, out Pieza p) => Apuntar(Input.mousePosition, out h, out p);
    bool Apuntar(Vector2 raton, out RaycastHit h, out Pieza p)
    {
        p = null;
        if (!Physics.Raycast(cam.ScreenPointToRay(raton), out h, 500)) return false;
        p = h.collider.GetComponentInParent<Pieza>();
        return true;
    }

    // ---------- seleccionar y mover ----------
    Pieza tocada; bool enRecuadro, conCtrl, lejos; Vector2 abajoEn, ratonEn; List<Pieza> previas = new List<Pieza>();
    /// Recuadro que se está dibujando, en píxeles de pantalla (y hacia arriba).
    public Rect? Recuadro => enRecuadro && lejos ? Rect.MinMaxRect(Mathf.Min(abajoEn.x, ratonEn.x), Mathf.Min(abajoEn.y, ratonEn.y), Mathf.Max(abajoEn.x, ratonEn.x), Mathf.Max(abajoEn.y, ratonEn.y)) : (Rect?)null;

    /// Como en el escritorio: clic elige, Ctrl+clic suma o quita, y arrastrar desde un hueco dibuja un recuadro.
    public void Raton(bool abajo, bool pulsado, Vector2 raton, bool ctrl, bool mayus)
    {
        var t = Taller.I;
        ratonEn = raton;
        if (abajo)
        {
            Apuntar(raton, out var h, out tocada);
            abajoEn = raton; conCtrl = ctrl; lejos = movido = false; acumulado = Vector3.zero;
            enRecuadro = !tocada; arrastrando = tocada && !ui.jarvis.Ocupado;
            if (tocada)
            {
                if (!ctrl && !grupo.Contains(tocada)) Elegir(tocada);
                plano = new Plane(Vector3.up, h.point); ultimo = h.point;
            }
            else { previas = ctrl ? grupo.ToList() : new List<Pieza>(); if (!ctrl) Elegir(null); }
        }
        // Unos píxeles de margen: un clic con pulso no debe mover nada.
        if (!lejos && (raton - abajoEn).magnitude > Screen.height / 150f) lejos = true;
        if (!pulsado)
        {
            if (tocada && !lejos)
            {
                if (conCtrl) ElegirVarias(grupo.Contains(tocada) ? grupo.Where(p => p != tocada).ToList() : grupo.Append(tocada).ToList());
                else if (Varias) Elegir(tocada);
            }
            tocada = null; arrastrando = enRecuadro = false;
            return;
        }
        if (enRecuadro && lejos)
        {
            var r = Recuadro.Value;
            var dentro = t.piezas.Values.Where(p => { var s = cam.WorldToScreenPoint(p.transform.position); return s.z > 0 && r.Contains((Vector2)s); });
            var ahora = previas.Where(p => p).Union(dentro).ToList();
            if (ahora.Count != grupo.Count || ahora.Any(p => !grupo.Contains(p))) ElegirVarias(ahora);
            return;
        }
        if (!arrastrando || !lejos || !tocada) return;
        if (!grupo.Contains(tocada)) Elegir(tocada);     // Ctrl+arrastrar una pieza sin elegir: mover fino
        Vector3 delta; var rayoR = cam.ScreenPointToRay(raton);
        if (mayus)
        {
            delta = Vector3.up * Input.GetAxisRaw("Mouse Y") * .06f * Mathf.Max(1, Vector3.Distance(cam.transform.position, tocada.transform.position) * .15f);
            if (plano.Raycast(rayoR, out var d0)) ultimo = rayoR.GetPoint(d0);
        }
        else
        {
            if (!plano.Raycast(rayoR, out var d) || d > 300) return;
            delta = rayoR.GetPoint(d) - ultimo; ultimo = rayoR.GetPoint(d);
        }
        acumulado += delta;
        // Con Ctrl se mueve libre; si no, a pasos de 10 cm.
        float paso = ctrl ? .001f : .1f;
        var mover = new Vector3(Paso(acumulado.x, paso), Paso(acumulado.y, paso), Paso(acumulado.z, paso));
        if (mover == Vector3.zero) return;
        acumulado -= mover;
        if (!movido) { t.Recordar(); movido = true; }
        var ids = Exacta || gizmo.tipo == Gizmo.Tipo.Mover ? gizmo.Ids(Seleccion) : t.Conjunto(Seleccion.d.id);
        float suelo = t.Limites(ids).min.y;
        if (suelo + mover.y < 0) mover.y = Mathf.Max(mover.y, -Mathf.Max(0, suelo));
        t.Transformar(ids, Vector3.zero, Quaternion.identity, mover);
    }

    static float Paso(float v, float p) => Mathf.Round(v / p) * p;

    // ---------- colocar ----------
    void Colocar()
    {
        if (fantasma == null || fantasmaDatos.tipo != tipoPieza)
        {
            QuitarFantasma();
            fantasmaDatos = Catalogo.Nueva(tipoPieza); fantasmaDatos.id = "fantasma";
            fantasma = Pieza.Crear(fantasmaDatos, transform);
            fantasma.Pintar(new Color(0, .3f, .4f));
            foreach (var c in fantasma.GetComponentsInChildren<Collider>()) c.gameObject.layer = 2;   // que el ratón no lo toque
        }
        if (!Apuntar(out var h, out var sobre)) { fantasma.gameObject.SetActive(false); return; }
        fantasma.gameObject.SetActive(true);
        var t = fantasmaDatos.tam.V();
        Quaternion rot = Quaternion.Euler(0, giroFantasma, 0);
        // Una rueda se pega de lado: su eje sale de la cara tocada.
        if (Catalogo.EsRueda(tipoPieza))
            rot = Quaternion.FromToRotation(Vector3.up, Mathf.Abs(h.normal.y) > .7f ? Vector3.right : h.normal) * Quaternion.Euler(0, giroFantasma, 0);
        else if (sobre && !Catalogo.EsMotor(tipoPieza) && tipoPieza != "globo") rot = Quaternion.Euler(0, sobre.transform.eulerAngles.y + giroFantasma, 0);
        // Hélices y engranajes giran sobre la cara tocada; un cañón apunta hacia delante, algo levantado.
        bool gira = tipoPieza == "engranaje" && sobre && Mathf.Abs(h.normal.y) < .7f;
        if (tipoPieza == "helice" || gira) rot = Quaternion.FromToRotation(Vector3.up, h.normal) * Quaternion.Euler(0, giroFantasma, 0);
        if (tipoPieza == "canon") rot *= Quaternion.Euler(75, 0, 0);
        var n = Quaternion.Inverse(rot) * h.normal;
        float medio = (Mathf.Abs(n.x) * t.x + Mathf.Abs(n.y) * t.y + Mathf.Abs(n.z) * t.z) / 2;
        var pos = h.point;
        for (int k = 0; k < 3; k++) if (Mathf.Abs(h.normal[k]) < .5f) pos[k] = Paso(pos[k], .1f);
        bool rueda = Catalogo.EsRueda(tipoPieza) && sobre && Mathf.Abs(h.normal.y) < .7f;
        pos += h.normal * (medio + (rueda || gira ? .05f : 0));
        fantasma.transform.SetPositionAndRotation(pos, rot);

        if (!Input.GetMouseButtonDown(0)) return;
        if (ui.jarvis.Ocupado) { Avisar(L("Espera a que Jarvis termine", "Wait for Jarvis to finish")); return; }
        var d = Vec.Clonar(fantasmaDatos);
        d.id = null; d.pos = pos.A(); d.rot = rot.eulerAngles.A();
        var inv = new InventoDatos(); inv.piezas.Add(d);
        var taller = Taller.I;
        taller.Recordar();
        var ids = taller.Agregar(inv, Vector3.zero, new List<string>());
        if (ids.Count == 0) { Avisar(L("Límite de piezas alcanzado", "Piece limit reached")); return; }
        if (sobre && unirAlColocar)
        {
            var c = new ConexionDatos { a = sobre.d.id, b = ids[0], tipo = rueda ? "motor" : gira ? "bisagra" : "fijo" };
            if (rueda) { c.velocidad = 150; c.fuerza = 800; c.control = "avance"; if (sobre.transform.InverseTransformPoint(pos).z > .05f) c.giro = 30; }   // las de delante dirigen
            taller.Conectar(c);
        }
        Elegir(taller.piezas[ids[0]]);
    }

    void QuitarFantasma() { if (fantasma) Destroy(fantasma.gameObject); fantasma = null; }

    // ---------- conectar ----------
    void Conectar()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        if (ui.jarvis.Ocupado) { Avisar(L("Espera a que Jarvis termine", "Wait for Jarvis to finish")); return; }
        Apuntar(out _, out var p);
        if (!p) { Origen = null; Elegir(null); return; }
        if (!Origen || Origen == p) { Origen = p; Elegir(p); Avisar(L("Ahora haz clic en la pieza que se moverá", "Now click the piece that will move")); return; }
        Taller.I.Recordar();
        var err = Taller.I.Conectar(new ConexionDatos { a = Origen.d.id, b = p.d.id, tipo = tipoConexion });
        Avisar(err ?? L($"{Id(Origen.d.id)} y {Id(p.d.id)} unidas: {N(tipoConexion)}", $"{Id(Origen.d.id)} and {Id(p.d.id)} joined: {N(tipoConexion)}"));
        Elegir(p); Origen = null;
    }

    void DibujarConexiones()
    {
        var t = Taller.I;
        int n = 0;
        if (!t.Simulando)
            foreach (var c in t.conexiones)
            {
                if (n >= 200) break;
                if (n == lineas.Count) lineas.Add(Linea(Color.white, .025f));
                var l = lineas[n++];
                l.enabled = true;
                l.startColor = l.endColor = ColorConexion(c.tipo);
                l.SetPosition(0, t.piezas[c.a].transform.position); l.SetPosition(1, t.piezas[c.b].transform.position);
            }
        for (; n < lineas.Count; n++) lineas[n].enabled = false;
    }

    public static Color ColorConexion(string t) =>
        t == "motor" ? new Color(1, .6f, .1f) : t == "bisagra" ? new Color(1, .9f, .3f) : t == "resorte" ? new Color(.4f, 1, .6f)
        : t == "cuerda" ? new Color(.85f, .75f, .55f) : t == "piston" ? new Color(.9f, .4f, 1) : new Color(.3f, .9f, 1);

    // ---------- agarrar durante la simulación ----------
    void Agarrar(bool sobreUI)
    {
        if (Input.GetMouseButtonDown(0) && !sobreUI && Apuntar(out var h, out var p) && p && p.cuerpo && !p.cuerpo.isKinematic)
        {
            var go = new GameObject("mano"); go.transform.position = h.point;
            go.AddComponent<Rigidbody>().isKinematic = true;
            mano = go.AddComponent<SpringJoint>();
            mano.autoConfigureConnectedAnchor = false;
            mano.connectedBody = p.cuerpo; mano.connectedAnchor = p.cuerpo.transform.InverseTransformPoint(h.point);
            mano.spring = p.cuerpo.mass * 60; mano.damper = p.cuerpo.mass * 8; mano.maxDistance = 0;
            distMano = h.distance;
            if (Fija) camaraFija.Enganchar(p);   // un clic elige a quién seguir
        }
        if (!mano) return;
        if (!Input.GetMouseButton(0) || !mano.connectedBody) { Soltar(); return; }
        mano.connectedBody.WakeUp();
        mano.transform.position = cam.ScreenPointToRay(Input.mousePosition).GetPoint(distMano);
        rayo.enabled = true;
        rayo.SetPosition(0, mano.transform.position); rayo.SetPosition(1, mano.connectedBody.transform.TransformPoint(mano.connectedAnchor));
    }

    void Soltar() { if (mano) Destroy(mano.gameObject); mano = null; if (rayo) rayo.enabled = false; }
}
