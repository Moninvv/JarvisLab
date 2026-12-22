using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Controles de colores sobre la selección: flechas para mover, aros para girar y tiradores para el tamaño.
/// Rojo = X, verde = Y (arriba), azul = Z. Todo se recalcula desde el estado inicial del arrastre, sin acumular error.
public class Gizmo : MonoBehaviour
{
    public enum Tipo { Mover, Girar, Tamano }
    public Tipo tipo;
    /// Por tipo: ¿afecta a todo lo unido o solo a la pieza?
    public readonly bool[] todo = { true, true, false };
    public bool Todo
    {
        get => Constructor.I.Varias || !Constructor.I.Exacta && todo[(int)tipo];
        set { todo[(int)tipo] = value; Constructor.I.Exacta = false; }
    }
    public bool Arrastrando => asa >= 0;
    public bool Encima => sobre >= 0;

    const int Centro = 3;
    static readonly Vector3[] Base = { Vector3.right, Vector3.up, Vector3.forward };
    static string[] Medidas => new[] { Idioma.L("Ancho", "Width"), Idioma.L("Alto", "Height"), Idioma.L("Fondo", "Depth") };

    Camera cam;
    Pieza pieza;
    readonly GameObject[] grupos = new GameObject[3];
    readonly MeshRenderer[,] asas = new MeshRenderer[3, 4];
    readonly Material[] colores = new Material[4];
    Material resalte;
    int asa = -1, sobre = -1;

    // Estado del arrastre
    Taller.Estado inicio;
    HashSet<string> ids;
    Vector3 origen0; Quaternion ejes0; float escala0, t0, suelo0; Vector2 raton0; Vector3 dir0; bool cambiado;

    void Awake()
    {
        cam = Camera.main;
        var sh = Resources.Load<Shader>("Gizmo");
        var c = new[] { new Color(1, .22f, .25f), new Color(.35f, .95f, .3f), new Color(.25f, .5f, 1), new Color(.92f, .92f, .92f) };
        for (int i = 0; i < 4; i++) colores[i] = new Material(sh) { color = c[i] };
        resalte = new Material(sh) { color = new Color(1, .9f, .2f) };
        var flecha = Torno(16, (0, 0), (.018f, 0), (.018f, .78f), (.07f, .78f), (0, 1));
        var tirador = Torno(4, (0, 0), (.02f, 0), (.02f, .86f), (.085f, .86f), (.085f, 1), (0, 1));
        var aro = Aro(1, .016f);
        for (int g = 0; g < 3; g++)
        {
            grupos[g] = new GameObject("gizmo " + (Tipo)g);
            grupos[g].transform.SetParent(transform, false);
            for (int k = 0; k < 3; k++) asas[g, k] = Asa(g, k, g == 0 ? flecha : g == 1 ? aro : tirador, Quaternion.FromToRotation(Vector3.up, Base[k]), 1);
            grupos[g].SetActive(false);
        }
        asas[2, Centro] = Asa(2, Centro, Pieza.Primitiva(PrimitiveType.Cube), Quaternion.identity, .2f);
    }

    MeshRenderer Asa(int g, int k, Mesh m, Quaternion r, float s)
    {
        var go = new GameObject("asa" + k);
        go.transform.SetParent(grupos[g].transform, false);
        go.transform.localRotation = r; go.transform.localScale = Vector3.one * s;
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = colores[k]; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return mr;
    }

    /// Piezas a las que afecta el tipo actual.
    public HashSet<string> Ids(Pieza p) => Constructor.I.Varias ? Constructor.I.IdsGrupo : Todo ? Taller.I.Conjunto(p.d.id) : new HashSet<string> { p.d.id };

    /// Se llama cada fotograma. Devuelve true si el ratón está ocupado con el gizmo.
    public bool Paso(Pieza p, bool visible, bool sobreUI)
    {
        if (!visible || !p) { Soltar(); Ocultar(); return false; }
        if (pieza != p) { Soltar(); pieza = p; }
        if (Arrastrando)
        {
            if (Input.GetMouseButton(0)) Arrastrar(Input.mousePosition); else Soltar();
        }
        else
        {
            Situar();
            sobre = sobreUI || Input.GetMouseButton(1) ? -1 : AsaEn(Input.mousePosition);
            if (sobre >= 0 && Input.GetMouseButtonDown(0)) Empezar(sobre, Input.mousePosition);
        }
        Situar();
        return Arrastrando || Encima;
    }

    public void Ocultar() { foreach (var g in grupos) g.SetActive(false); sobre = -1; pieza = null; }

    public void Fijar(Pieza p) { pieza = p; Situar(); }

    void Situar()
    {
        Vector3 o = Todo ? Taller.I.Limites(Ids(pieza)).center : pieza.transform.position;
        if (Arrastrando && tipo == Tipo.Girar) o = origen0;
        var r = tipo == Tipo.Tamano && !Todo ? pieza.transform.rotation : Quaternion.identity;
        float s = Mathf.Max(.2f, Vector3.Dot(o - cam.transform.position, cam.transform.forward)) * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * .32f;
        for (int g = 0; g < 3; g++)
        {
            grupos[g].SetActive(g == (int)tipo);
            if (g != (int)tipo) continue;
            grupos[g].transform.SetPositionAndRotation(o, r);
            grupos[g].transform.localScale = Vector3.one * s;
            for (int k = 0; k < 4; k++) if (asas[g, k]) asas[g, k].sharedMaterial = k == (Arrastrando ? asa : sobre) ? resalte : colores[k];
        }
    }

    Transform T => grupos[(int)tipo].transform;
    /// Punto del mundo donde se agarra un asa (en los aros, según el ángulo).
    public Vector3 Punto(int k, float grados = 0) =>
        k == Centro ? T.position
        : tipo == Tipo.Girar ? T.TransformPoint(Quaternion.AngleAxis(grados, Base[k]) * Base[(k + 1) % 3])
        : T.TransformPoint(Base[k] * .9f);

    int AsaEn(Vector2 m)
    {
        float margen = Screen.height / 60f, mejor = margen; int r = -1;
        void Mirar(int k, float d) { if (d < mejor) { mejor = d; r = k; } }
        if (tipo == Tipo.Tamano && Vector2.Distance(m, P(T.position)) < margen * 1.3f) return Centro;
        for (int k = 0; k < 3; k++)
        {
            if (tipo != Tipo.Girar) { Mirar(k, Segmento(m, P(T.TransformPoint(Base[k] * .2f)), P(T.TransformPoint(Base[k])))); continue; }
            for (int a = 0; a < 360; a += 6) Mirar(k, Segmento(m, P(Punto(k, a)), P(Punto(k, a + 6))));
        }
        return r;
    }

    Vector2 P(Vector3 w) { var s = cam.WorldToScreenPoint(w); return s.z > 0 ? (Vector2)s : Vector2.one * -1e5f; }

    static float Segmento(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a; float u = d.sqrMagnitude < .001f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
        return Vector2.Distance(p, a + d * u);
    }

    // ---------- arrastre ----------
    public void Empezar(int k, Vector2 raton)
    {
        var t = Taller.I;
        asa = k; ids = Ids(pieza); inicio = t.Capturar();
        origen0 = T.position; ejes0 = T.rotation; escala0 = T.localScale.x; raton0 = raton; cambiado = false;
        suelo0 = t.Limites(ids).min.y;
        if (k == Centro) return;
        if (tipo == Tipo.Girar) { if (!EnPlano(raton, out dir0)) dir0 = Vector3.zero; }
        else SobreEje(raton, out t0);
    }

    Vector3 Eje(int k) => ejes0 * Base[k];

    bool SobreEje(Vector2 raton, out float t)
    {
        var r = cam.ScreenPointToRay(raton); var u = Eje(asa); var w = origen0 - r.origin;
        float b = Vector3.Dot(u, r.direction), den = 1 - b * b;
        t = den < .002f ? 0 : (b * Vector3.Dot(r.direction, w) - Vector3.Dot(u, w)) / den;
        return den >= .002f;
    }

    bool EnPlano(Vector2 raton, out Vector3 dir)
    {
        dir = Vector3.zero;
        var r = cam.ScreenPointToRay(raton);
        // Con el aro casi de canto el plano no sirve: se usará el movimiento del ratón.
        if (Mathf.Abs(Vector3.Dot(r.direction, Eje(asa))) < .15f || !new Plane(Eje(asa), origen0).Raycast(r, out var d)) return false;
        dir = r.GetPoint(d) - origen0;
        return dir.sqrMagnitude > 1e-6f;
    }

    static float Redondear(float v, float paso) => Input.GetKey(KeyCode.LeftControl) ? v : Mathf.Round(v / paso) * paso;

    public void Arrastrar(Vector2 raton)
    {
        var t = Taller.I;
        string dato; float valor; float delta = 0;
        if (asa != Centro && tipo != Tipo.Girar) { if (!SobreEje(raton, out var u) || Mathf.Abs(u - t0) > 500) return; delta = u - t0; }

        if (tipo == Tipo.Mover) valor = Redondear(delta, .1f);
        else if (tipo == Tipo.Girar)
        {
            float g = dir0 != Vector3.zero && EnPlano(raton, out var dir) ? Vector3.SignedAngle(dir0, dir, Eje(asa)) : ((raton.x - raton0.x) - (raton.y - raton0.y)) * .4f;
            valor = Redondear(g, 15);
        }
        else if (asa == Centro || Todo)
        {
            float f = asa == Centro ? 1 + (raton.x - raton0.x + raton.y - raton0.y) / (Screen.height * .2f) : 1 + delta / escala0;
            valor = Mathf.Max(.05f, Redondear(f, .05f));
        }
        else valor = Mathf.Max(.05f, Redondear(inicio.piezas[pieza.d.id].tam[asa] + delta, .1f));

        bool neutro = tipo != Tipo.Tamano ? Mathf.Abs(valor) < 1e-4f : asa == Centro || Todo ? Mathf.Abs(valor - 1) < 1e-4f : false;
        if (neutro && !cambiado) return;
        if (!cambiado) { t.Recordar(); cambiado = true; }
        t.Fijar(inicio, ids);

        if (tipo == Tipo.Mover)
        {
            var mover = Eje(asa) * valor;
            mover.y = Mathf.Max(mover.y, -Mathf.Max(0, suelo0));
            t.Transformar(ids, Vector3.zero, Quaternion.identity, mover);
            dato = $"{"XYZ"[asa]}: {Vector3.Dot(mover, Eje(asa)):+0.00;-0.00;0} m";
        }
        else if (tipo == Tipo.Girar)
        {
            t.Transformar(ids, origen0, Quaternion.AngleAxis(valor, Eje(asa)), Vector3.zero);
            dato = $"{valor:0}°";
        }
        else if (asa == Centro || Todo)
        {
            float f = t.Escalar(ids, origen0, valor);
            dato = Idioma.L("Tamaño", "Size") + $" x{f:0.00}";
        }
        else
        {
            t.Estirar(pieza.d.id, asa, valor);
            dato = $"{Medidas[asa]}: {pieza.d.tam[asa]:0.00} m";
        }
        Constructor.I.Repintar();
        Constructor.I.Avisar(dato);
    }

    public void Soltar()
    {
        if (!Arrastrando) return;
        asa = -1;
        if (!cambiado || !pieza) return;
        Taller.I.SacarDelSuelo(Constructor.I.Varias ? ids : Taller.I.Conjunto(pieza.d.id), suelo0);
    }

    // ---------- mallas ----------
    static Mesh Torno(int n, params (float r, float y)[] perfil)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < n; i++)
            for (int k = 1; k < perfil.Length; k++)
            {
                Vector3 V(int a, (float r, float y) q) { float g = (a + .5f) * Mathf.PI * 2 / n; return new Vector3(Mathf.Cos(g) * q.r, q.y, Mathf.Sin(g) * q.r); }
                Cuadro(v, t, V(i, perfil[k - 1]), V(i, perfil[k]), V(i + 1, perfil[k]), V(i + 1, perfil[k - 1]));
            }
        return Malla(v, t);
    }

    static Mesh Aro(float radio, float tubo)
    {
        const int n = 72, m = 8;
        Vector3 V(int i, int j)
        {
            float a = i * Mathf.PI * 2 / n, b = j * Mathf.PI * 2 / m, r = radio + Mathf.Cos(b) * tubo;
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * tubo, Mathf.Sin(a) * r);
        }
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) Cuadro(v, t, V(i, j), V(i, j + 1), V(i + 1, j + 1), V(i + 1, j));
        return Malla(v, t);
    }

    static void Cuadro(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    { int i = v.Count; v.AddRange(new[] { a, b, c, d }); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }

    static Mesh Malla(List<Vector3> v, List<int> t) { var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
}
