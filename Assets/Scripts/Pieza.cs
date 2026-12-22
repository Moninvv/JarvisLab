using System.Collections.Generic;
using UnityEngine;

/// Representación visual y física de una pieza.
public class Pieza : MonoBehaviour
{
    public PiezaDatos d;
    public Rigidbody cuerpo;                 // solo existe mientras se simula
    public bool pilotada;                    // su fuerza la pone Avion
    public float llama;                      // y también su chorro, de 0 a 1
    Material mat;
    readonly List<Material> materiales = new List<Material>();
    Light luz;
    Transform chorro, movil;                 // llama; aspas o flechas que se mueven
    Quaternion movilGiro = Quaternion.identity; float avanceCinta, proximo, mecha; bool explotado;
    static readonly Dictionary<string, Mesh> mallas = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, PhysicsMaterial> fisicos = new Dictionary<string, PhysicsMaterial>();
    static readonly Collider[] cerca = new Collider[64];

    static bool EsRedonda(string t) => t == "cilindro" || Catalogo.EsRueda(t) || t == "neon" || t == "propulsor" || t == "ventilador" || t == "estabilizador";
    static bool EsEsfera(string t) => t == "esfera" || t == "globo" || t == "luz";

    public static Pieza Crear(PiezaDatos datos, Transform padre)
    {
        var go = new GameObject(datos.id);
        go.transform.SetParent(padre, false);
        var p = go.AddComponent<Pieza>();
        p.d = datos;
        p.Rehacer();
        return p;
    }

    public float Volumen
    {
        get
        {
            float v = d.tam[0] * d.tam[1] * d.tam[2];
            if (EsEsfera(d.tipo)) return v * Mathf.PI / 6;
            if (EsRedonda(d.tipo) || d.tipo == "capsula") return v * Mathf.PI / 4;
            var f = Catalogo.EsRueda(d.tipo) ? null : Formas.De(d.tipo);
            if (f != null) return v * f.volumen;
            return d.tipo == "rampa" ? v / 2 : d.tipo == "cono" ? v * Mathf.PI / 12 : d.tipo == "ala" ? v * .55f : v;
        }
    }
    public float Masa => Mathf.Clamp(d.masa > 0 ? d.masa : Volumen * Catalogo.Materiales[d.material].densidad, .05f, 200000f);

    public void Rehacer()
    {
        // Destroy es diferido: se separan ya para que nadie encuentre las partes viejas.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var h = transform.GetChild(i).gameObject;
            h.SetActive(false); h.transform.SetParent(null); Destroy(h);
        }
        foreach (var m in materiales) Destroy(m);
        materiales.Clear();
        foreach (var c in GetComponents<Collider>()) DestroyImmediate(c);
        luz = null; chorro = movil = null;
        transform.SetPositionAndRotation(d.pos.V(), Quaternion.Euler(d.rot.V()));
        if (EsEsfera(d.tipo)) d.tam[1] = d.tam[2] = d.tam[0];
        if (d.tipo == "capsula") { d.tam[2] = d.tam[0]; d.tam[1] = Mathf.Max(d.tam[1], d.tam[0]); }

        var vis = new GameObject("visual");
        vis.transform.SetParent(transform, false);
        vis.transform.localScale = d.tam.V();
        var mf = vis.AddComponent<MeshFilter>();
        var mr = vis.AddComponent<MeshRenderer>();
        Collider col; var forma = Formas.De(d.tipo);
        if (EsEsfera(d.tipo))
        {
            mf.sharedMesh = Primitiva(PrimitiveType.Sphere);
            var s = gameObject.AddComponent<SphereCollider>(); s.radius = d.tam[0] / 2; col = s;
        }
        else if (d.tipo == "capsula")
        {
            mf.sharedMesh = Primitiva(PrimitiveType.Capsule);
            vis.transform.localScale = new Vector3(d.tam[0], d.tam[1] / 2, d.tam[2]);
            var c = gameObject.AddComponent<CapsuleCollider>(); c.radius = d.tam[0] / 2; c.height = d.tam[1]; col = c;
        }
        else if (EsRedonda(d.tipo) || d.tipo == "rampa" || d.tipo == "ala" || d.tipo == "cono")
        {
            mf.sharedMesh = d.tipo == "rampa" ? Rampa() : d.tipo == "ala" ? Ala() : d.tipo == "cono" ? Cono() : Cilindro();
            var choque = new GameObject("choque");   // aparte del visual, para poder encogerlo al rodar
            choque.transform.SetParent(transform, false); choque.transform.localScale = d.tam.V();
            var mc = choque.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = true; col = mc;
        }
        else if (forma != null)
        {
            var choque = new GameObject("choque");
            choque.transform.SetParent(transform, false); choque.transform.localScale = d.tam.V(); col = null;
            foreach (var c in forma.choques)
            {
                if (c.malla) { var mc = choque.AddComponent<MeshCollider>(); mc.sharedMesh = c.malla; mc.convex = true; col = mc; }
                else { var b = choque.AddComponent<BoxCollider>(); b.center = c.centro; b.size = c.medida; col = b; }
                col.sharedMaterial = Fisico(d.material, false, d.tipo == "cinta");
            }
        }
        else
        {
            mf.sharedMesh = Primitiva(PrimitiveType.Cube);
            var b = gameObject.AddComponent<BoxCollider>(); b.size = d.tam.V(); col = b;
        }
        if (forma == null || Catalogo.EsRueda(d.tipo)) col.sharedMaterial = Fisico(d.material, Catalogo.EsRueda(d.tipo));

        mat = NuevoMaterial(d.material == "cristal");
        mr.sharedMaterial = mat;
        if (forma != null) Vestir(forma, vis.transform, mf);
        if (d.tipo == "rueda")
        {
            Adorno(PrimitiveType.Cube, Vector3.zero, new Vector3(d.tam[0] * .75f, d.tam[1] * 1.06f, d.tam[0] * .12f), new Color(.75f, .8f, .85f), 0);
            Adorno(PrimitiveType.Cube, Vector3.zero, new Vector3(d.tam[0] * .12f, d.tam[1] * 1.06f, d.tam[0] * .75f), new Color(.75f, .8f, .85f), 0);
        }
        if (d.tipo == "ventilador")
            Adorno(PrimitiveType.Cube, Vector3.zero, new Vector3(d.tam[0] * .85f, d.tam[1] * 1.1f, d.tam[0] * .15f), Color.white, 0);
        if (d.tipo == "propulsor")
        {
            chorro = Adorno(PrimitiveType.Capsule, new Vector3(0, -d.tam[1], 0), new Vector3(d.tam[0] * .55f, d.tam[1] * .6f, d.tam[0] * .55f), new Color(1f, .55f, .15f), 5).transform;
            chorro.gameObject.SetActive(false);
        }
        if (d.tipo == "estabilizador")
        {
            Adorno(PrimitiveType.Cylinder, Vector3.zero, new Vector3(d.tam[0] * 1.03f, d.tam[1] * .16f, d.tam[2] * 1.03f), new Color(.15f, .17f, .2f), 0);
            Adorno(PrimitiveType.Sphere, new Vector3(0, d.tam[1] * .5f, 0), new Vector3(d.tam[0] * .4f, d.tam[1] * .5f, d.tam[2] * .4f), new Color(.45f, .92f, 1), 1);
        }
        if (d.tipo == "globo") Adorno(PrimitiveType.Capsule, new Vector3(0, -d.tam[1] * .5f, 0), new Vector3(d.tam[0] * .1f, d.tam[1] * .05f, d.tam[2] * .1f), new Color(.9f, .85f, .75f), 0);
        if (d.tipo == "luz")
        {
            luz = new GameObject("foco").AddComponent<Light>();
            luz.transform.SetParent(transform, false);
            luz.type = LightType.Point; luz.range = 12;
        }
        Pintar(Color.black);
    }

    Material NuevoMaterial(bool cristal) { var m = new Material(Resources.Load<Material>(cristal ? "Cristal" : "Base")); materiales.Add(m); return m; }

    /// Aspecto de las piezas de varias partes: la del color de la pieza va en el visual principal; las demás, cada una con el suyo.
    void Vestir(Formas.Forma forma, Transform vis, MeshFilter principal)
    {
        foreach (var x in forma.vistas)
        {
            if (x.color == null && !x.movil && !Catalogo.EsRueda(d.tipo)) { principal.sharedMesh = x.malla; continue; }
            var padre = vis;
            if (x.movil)
            {
                if (!movil) { movil = new GameObject("movil").transform; movil.SetParent(transform, false); }
                padre = movil;
            }
            var go = new GameObject("parte"); go.transform.SetParent(padre, false);
            if (x.movil) go.transform.localScale = d.tam.V();
            go.AddComponent<MeshFilter>().sharedMesh = x.malla;
            var m = mat;
            if (x.color != null)
            {
                m = NuevoMaterial(x.color == "cristal");
                var c = Catalogo.Materiales["cristal"].color; if (x.color != "cristal") Catalogo.Color(x.color, out c);
                c.a = x.color == "cristal" ? .35f : 1;
                m.SetColor("_BaseColor", c); m.SetColor("_EmissionColor", c * x.brillo); m.SetFloat("_Smoothness", x.color == "cristal" ? .95f : .4f);
            }
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
    }

    GameObject Adorno(PrimitiveType t, Vector3 p, Vector3 s, Color c, float emision)
    {
        var go = new GameObject("adorno");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = p; go.transform.localScale = s;
        go.AddComponent<MeshFilter>().sharedMesh = Primitiva(t);
        var m = new Material(Resources.Load<Material>("Base"));
        materiales.Add(m);
        m.SetColor("_BaseColor", c); m.SetColor("_EmissionColor", c * emision);
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    /// Aplica color; "resalte" es el brillo de selección.
    public void Pintar(Color resalte)
    {
        var info = Catalogo.Materiales[d.material];
        if (!Catalogo.Color(d.color, out var c)) c = info.color;
        if (d.material == "cristal") c.a = .35f;
        mat.SetColor("_BaseColor", c);
        mat.SetFloat("_Metallic", info.metalico);
        mat.SetFloat("_Smoothness", info.brillo);
        var em = d.tipo == "luz" ? c * 3 : d.tipo == "neon" ? c * 2.5f : d.tipo == "iman" || d.tipo == "estabilizador" ? c * .5f : Color.black;
        mat.SetColor("_EmissionColor", em + resalte);
        if (luz) { luz.color = c; luz.intensity = d.potencia; }
    }

    void Update()
    {
        bool sim = cuerpo != null;
        if (luz) luz.enabled = !sim || Entrada.Valor(d.control) > .01f;
        if (movil)
        {
            float v = !sim ? 0 : pilotada ? llama : Entrada.Valor(d.control);
            if (d.tipo == "cinta") { avanceCinta = Mathf.Repeat(avanceCinta + v * d.potencia * Time.deltaTime / d.tam[2], 1 / 6f); movil.localPosition = new Vector3(0, 0, avanceCinta * d.tam[2]); }
            else { movilGiro *= Quaternion.Euler(0, v * 1400 * Time.deltaTime, 0); movil.localRotation = movilGiro; }
        }
        if (chorro)
        {
            float v = !sim ? 0 : pilotada ? llama : Entrada.Valor(d.control);
            chorro.gameObject.SetActive(Mathf.Abs(v) > .01f);
            chorro.localScale = new Vector3(d.tam[0] * .55f, d.tam[1] * (.5f + .15f * Mathf.PerlinNoise(Time.time * 20, 0)), d.tam[0] * .55f);
        }
    }

    void FixedUpdate()
    {
        if (cuerpo == null || pilotada || !Catalogo.EsActivo(d.tipo)) return;
        float v = Entrada.Valor(d.control);
        if (d.tipo == "explosivo") { Mecha(v); return; }
        if (v == 0) return;
        switch (d.tipo)
        {
            case "helice":
            case "propulsor": cuerpo.AddForceAtPosition(transform.up * d.potencia * v, transform.position); break;
            case "globo": cuerpo.AddForceAtPosition(Vector3.up * d.potencia * v, transform.position); break;
            case "estabilizador":
                // Resorte y freno angular: devuelve el "arriba" de la pieza a la vertical.
                var par = Vector3.Cross(transform.up, Vector3.up) * d.potencia - cuerpo.angularVelocity * d.potencia * .35f;
                cuerpo.AddTorque(Vector3.ClampMagnitude(par, d.potencia));
                break;
            case "iman": Campo(8, v, true); break;
            case "ventilador": Campo(8, v, false); break;
            case "flotador": Flotar(v); break;
            case "trampolin": Rebotar(v); break;
            case "cinta": Llevar(v); break;
            case "canon": Disparar(v); break;
        }
    }

    static readonly HashSet<Pieza> vistas = new HashSet<Pieza>();

    void Campo(float radio, float v, bool iman)
    {
        vistas.Clear();   // una pieza puede tener varios colisionadores: cuenta una vez
        int n = Physics.OverlapSphereNonAlloc(transform.position, radio, cerca);
        for (int i = 0; i < n; i++)
        {
            var p = cerca[i].GetComponentInParent<Pieza>();
            if (!p || !p.cuerpo || p.cuerpo == cuerpo || !vistas.Add(p)) continue;
            var dif = p.transform.position - transform.position;
            float dist = Mathf.Max(dif.magnitude, .3f);
            if (iman)
            {
                if (p.d.material != "metal") continue;
                var f = -dif / dist * (d.potencia * v / (dist * dist + .5f));
                p.cuerpo.AddForceAtPosition(f, p.transform.position);
                cuerpo.AddForceAtPosition(-f, transform.position);
            }
            else if (Vector3.Angle(transform.up, dif) < 35)
                p.cuerpo.AddForceAtPosition(transform.up * d.potencia * v * (1 - Mathf.Min(1, dist / radio)), p.transform.position);
        }
    }

    // ---------- máquinas ----------
    /// Empuja más cuanto más cerca está el suelo, y frena un poco para que no patine sin fin.
    void Flotar(float v)
    {
        const float alcance = 1.6f;
        int n = Physics.RaycastNonAlloc(transform.position, Vector3.down, rayos, alcance); float d0 = alcance;
        for (int i = 0; i < n; i++) if (rayos[i].rigidbody != cuerpo) d0 = Mathf.Min(d0, rayos[i].distance);
        if (d0 >= alcance) return;
        var vel = cuerpo.GetPointVelocity(transform.position);
        float sube = Mathf.Max(0, 2 * (1 - d0 / alcance) - vel.y * .25f);
        cuerpo.AddForceAtPosition((Vector3.up * sube - new Vector3(vel.x, 0, vel.z) * .04f) * d.potencia * v, transform.position);
    }

    /// Lo que está apoyado en la cara de arriba.
    int Encima(float alto) => Physics.OverlapBoxNonAlloc(transform.position + transform.up * (d.tam[1] / 2 + alto / 2), new Vector3(d.tam[0] * .47f, alto / 2, d.tam[2] * .47f), cerca, transform.rotation);

    static readonly HashSet<Rigidbody> tocados = new HashSet<Rigidbody>();
    static readonly RaycastHit[] rayos = new RaycastHit[16];

    /// potencia = velocidad de salida, en m/s.
    void Rebotar(float v)
    {
        int n = Encima(.08f); tocados.Clear();
        for (int i = 0; i < n; i++)
        {
            var r = cerca[i].attachedRigidbody;
            if (!r || r.isKinematic || r == cuerpo || tocados.Contains(r)) continue;
            float sube = Vector3.Dot(r.linearVelocity - cuerpo.GetPointVelocity(transform.position), transform.up);
            if (sube > 1) continue;
            // Un coche entero sale volando, no solo la rueda que ha tocado.
            foreach (var j in Taller.I.Juntos(r)) if (tocados.Add(j) && !j.isKinematic && j != cuerpo) j.AddForce(transform.up * (d.potencia * v - sube), ForceMode.VelocityChange);
        }
    }

    /// potencia = velocidad de la cinta, en m/s.
    void Llevar(float v)
    {
        int n = Encima(.08f); tocados.Clear(); float tope = 12 * Time.fixedDeltaTime; var propia = cuerpo.linearVelocity;
        for (int i = 0; i < n; i++)
        {
            var r = cerca[i].attachedRigidbody;
            if (!r || r.isKinematic || r == cuerpo || !tocados.Add(r)) continue;
            // Entre dos cintas manda la que tiene debajo el centro del objeto.
            var c = transform.InverseTransformPoint(r.worldCenterOfMass);
            if (Mathf.Abs(c.x) > d.tam[0] / 2 || Mathf.Abs(c.z) > d.tam[2] / 2) continue;
            float lado = Mathf.Sign(c.x) * Mathf.Max(0, Mathf.Abs(c.x) - d.tam[0] * .12f) * 2;   // lo lleva hacia el centro, para que no se caiga en las curvas
            var rel = r.linearVelocity - propia;
            r.AddForce(transform.forward * Mathf.Clamp(d.potencia * v - Vector3.Dot(rel, transform.forward), -tope, tope) - transform.right * Mathf.Clamp(Vector3.Dot(rel, transform.right) + lado, -tope, tope), ForceMode.VelocityChange);
        }
    }

    /// potencia = velocidad de la bola, en m/s.
    void Disparar(float v)
    {
        if (v < .5f || Time.fixedTime < proximo) return;
        proximo = Time.fixedTime + (d.control == "siempre" ? 1.5f : .6f);
        float r = Mathf.Min(d.tam[0], d.tam[2]) * .27f;
        var go = new GameObject("bala");
        go.transform.position = transform.position + transform.up * (d.tam[1] / 2 + r + .05f); go.transform.localScale = Vector3.one * r * 2;
        go.AddComponent<MeshFilter>().sharedMesh = Primitiva(PrimitiveType.Sphere);
        var m = go.AddComponent<MeshRenderer>(); m.material = Resources.Load<Material>("Base"); m.material.SetColor("_BaseColor", new Color(.12f, .13f, .15f)); m.material.SetFloat("_Metallic", .8f);
        go.AddComponent<SphereCollider>().sharedMaterial = Fisico("metal", false);
        var b = go.AddComponent<Rigidbody>();
        b.mass = Mathf.Clamp(4.19f * r * r * r * 2700, .5f, 800); b.interpolation = RigidbodyInterpolation.Interpolate; b.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        b.linearVelocity = cuerpo.GetPointVelocity(transform.position) + transform.up * d.potencia;
        // La mitad del retroceso real: se nota, pero no vuelca el tanque.
        cuerpo.AddForceAtPosition(-transform.up * b.mass * d.potencia * .5f, transform.position, ForceMode.Impulse);
        Taller.I.Suelto(go, 12);
        Destello.Crear(transform.position + transform.up * d.tam[1] / 2, r * 5, .12f);
    }

    void Mecha(float v)
    {
        if (explotado) return;
        if (mecha == 0 && v > .5f) mecha = d.control == "siempre" ? 2 : .01f;
        if (mecha == 0 || (mecha -= Time.fixedDeltaTime) > 0) return;
        explotado = true;
        float radio = 5 + Mathf.Sqrt(Mathf.Abs(d.potencia)) * .03f; var centro = transform.position; tocados.Clear();
        foreach (var c in Physics.OverlapSphere(centro, radio))
        {
            var p = c.GetComponentInParent<Pieza>(); var r = c.attachedRigidbody;
            float cuanto = 1 - Mathf.Min(1, Vector3.Distance(centro, c.bounds.center) / radio);
            if (p && p != this && p.d.tipo == "explosivo" && !p.explotado && p.mecha <= 0) p.mecha = .15f;   // en cadena
            if (!r || r.isKinematic || p == this || !tocados.Add(r)) continue;
            var dir = (r.worldCenterOfMass - centro).normalized + Vector3.up * .6f;
            r.AddForceAtPosition(dir * Mathf.Min(13, Mathf.Abs(d.potencia) * cuanto / r.mass) * r.mass, Vector3.Lerp(r.worldCenterOfMass, c.ClosestPointOnBounds(centro), .3f), ForceMode.Impulse);
        }
        Destello.Crear(centro, radio * .8f, .45f);
        Mostrar(false); Chocar(false);
        if (cuerpo.GetComponentsInChildren<Pieza>().Length == 1) cuerpo.isKinematic = true;
    }

    /// Al volver al diseño: lo que explotó reaparece y el cañón queda listo.
    public void Reposo()
    {
        if (explotado) { Mostrar(true); Chocar(true); }
        explotado = false; mecha = proximo = 0; llama = 0;
    }

    /// Para la foto: con la llama a la vista y la luz sin deslumbrar.
    public void Encendida() { if (chorro) chorro.gameObject.SetActive(true); if (luz) mat.SetColor("_EmissionColor", mat.GetColor("_BaseColor") * .3f); }

    public void Mostrar(bool si) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = si; }
    /// Por capas: desactivar el colisionador olvidaría con quién no debe chocar.
    public void Chocar(bool si) { foreach (var c in GetComponentsInChildren<Collider>()) c.excludeLayers = si ? 0 : ~0; }

    public Bounds Limites()
    {
        Physics.SyncTransforms();
        if (Catalogo.EsRueda(d.tipo) || Formas.De(d.tipo) == null) return GetComponentInChildren<Collider>().bounds;
        var todos = GetComponentsInChildren<Collider>(); var b = todos[0].bounds;
        foreach (var c in todos) b.Encapsulate(c.bounds);
        return b;
    }

    // ---------- mallas ----------
    /// Las ruedas agarran como su material, pero no botan: una llanta no es una pelota.
    static PhysicsMaterial Fisico(string m, bool rueda, bool cinta = false)
    {
        string clave = cinta ? "cinta" : rueda ? "rueda " + m : m;
        if (fisicos.TryGetValue(clave, out var f)) return f;
        var i = Catalogo.Materiales[m];
        // La cinta mueve ella misma lo que lleva: el rozamiento solo volcaría las cajas.
        if (cinta) return fisicos[clave] = new PhysicsMaterial(clave) { dynamicFriction = 0, staticFriction = 0, bounciness = 0, frictionCombine = PhysicsMaterialCombine.Minimum };
        if (rueda) return fisicos[clave] = new PhysicsMaterial(clave) { dynamicFriction = i.friccion, staticFriction = i.friccion * 1.1f, bounciness = 0, bounceCombine = PhysicsMaterialCombine.Minimum };
        return fisicos[clave] = new PhysicsMaterial(m) { dynamicFriction = i.friccion, staticFriction = i.friccion * 1.1f, bounciness = i.rebote, bounceCombine = PhysicsMaterialCombine.Average };
    }

    public static Mesh Primitiva(PrimitiveType t)
    {
        if (mallas.TryGetValue(t.ToString(), out var m) && m) return m;
        var go = GameObject.CreatePrimitive(t);
        m = go.GetComponent<MeshFilter>().sharedMesh;
        DestroyImmediate(go);
        return mallas[t.ToString()] = m;
    }

    /// Rueda montada en un eje: apoya sobre una esfera. Un cilindro es un polígono, y a mucha velocidad
    /// sus caras planas golpean el suelo como si hubiera topes.
    public void Rodadura(bool si)
    {
        if (!Catalogo.EsRueda(d.tipo)) return;
        var e = GetComponent<SphereCollider>();
        if (si == (e != null)) return;
        if (si)
        {
            e = gameObject.AddComponent<SphereCollider>();
            e.radius = Mathf.Max(d.tam[0], d.tam[2]) / 2; e.sharedMaterial = Fisico(d.material, true);
        }
        else DestroyImmediate(e);
        transform.Find("choque").localScale = Vector3.Scale(d.tam.V(), si ? new Vector3(.93f, 1, .93f) : Vector3.one);
    }

    public static Mesh Cilindro()
    {
        if (mallas.TryGetValue("cil", out var m) && m) return m;
        const int n = 40;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
            Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .5f, q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * .5f, h = Vector3.up * .5f;
            Cara(v, t, p - h, p + h, q + h, q - h);
            Cara(v, t, h, q + h, p + h);
            Cara(v, t, -h, p - h, q - h);
        }
        return mallas["cil"] = Malla(v, t);
    }

    /// Punta hacia Y local.
    public static Mesh Cono()
    {
        if (mallas.TryGetValue("cono", out var m) && m) return m;
        const int n = 40;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
            Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .5f, q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * .5f, h = Vector3.up * .5f;
            Cara(v, t, p - h, h, q - h);
            Cara(v, t, -h, p - h, q - h);
        }
        return mallas["cono"] = Malla(v, t);
    }

    /// Media ala en flecha: raíz en -X, punta en +X, borde de ataque hacia +Z. Girada 180° en Z es la del otro lado.
    static Mesh Ala()
    {
        if (mallas.TryGetValue("ala", out var m) && m) return m;
        var v = new List<Vector3>(); var t = new List<int>();
        Vector3 a = new Vector3(-.5f, .5f, -.5f), b = new Vector3(-.5f, .5f, .5f), c = new Vector3(.5f, .3f, -.13f), e = new Vector3(.5f, .3f, -.38f);
        Vector3 B(Vector3 p) => new Vector3(p.x, -p.y, p.z);
        Cara(v, t, a, b, c, e);
        Cara(v, t, B(a), B(e), B(c), B(b));
        Cara(v, t, B(b), B(c), c, b);
        Cara(v, t, B(c), B(e), e, c);
        Cara(v, t, B(e), B(a), a, e);
        Cara(v, t, B(a), B(b), b, a);
        return mallas["ala"] = Malla(v, t);
    }

    static Mesh Rampa()
    {
        if (mallas.TryGetValue("rampa", out var m) && m) return m;
        var v = new List<Vector3>(); var t = new List<int>();
        Vector3 a = new Vector3(-.5f, -.5f, -.5f), b = new Vector3(.5f, -.5f, -.5f), c = new Vector3(.5f, -.5f, .5f), e = new Vector3(-.5f, -.5f, .5f),
                f = new Vector3(-.5f, .5f, .5f), g = new Vector3(.5f, .5f, .5f);
        Cara(v, t, a, b, c, e);
        Cara(v, t, a, f, g, b);
        Cara(v, t, e, c, g, f);
        Cara(v, t, a, e, f);
        Cara(v, t, b, g, c);
        return mallas["rampa"] = Malla(v, t);
    }

    public static void Cara(List<Vector3> v, List<int> t, params Vector3[] p)
    {
        int i = v.Count; v.AddRange(p);
        for (int k = 2; k < p.Length; k++) { t.Add(i); t.Add(i + k - 1); t.Add(i + k); }
    }

    public static Mesh Malla(List<Vector3> v, List<int> t)
    {
        var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    void OnDestroy() { foreach (var m in materiales) if (m) Destroy(m); }
}

/// Fogonazo: una bola de luz que crece y se apaga.
public class Destello : MonoBehaviour
{
    float t, dura, tam; Material m; Light luz;

    public static void Crear(Vector3 donde, float tam, float dura)
    {
        var go = new GameObject("destello"); go.transform.position = donde; go.transform.localScale = Vector3.zero;
        go.AddComponent<MeshFilter>().sharedMesh = Pieza.Primitiva(PrimitiveType.Sphere);
        var d = go.AddComponent<Destello>(); d.tam = tam; d.dura = dura;
        d.m = new Material(Resources.Load<Material>("Cristal")); go.AddComponent<MeshRenderer>().sharedMaterial = d.m;
        d.luz = go.AddComponent<Light>(); d.luz.type = LightType.Point; d.luz.range = tam * 4; d.luz.color = new Color(1, .6f, .25f);
        d.Update();
    }

    void Update()
    {
        t += Time.deltaTime; float k = Mathf.Clamp01(t / dura), resto = 1 - k;
        transform.localScale = Vector3.one * tam * Mathf.Sqrt(k);
        m.SetColor("_BaseColor", new Color(1, .55f, .15f, resto * .7f)); m.SetColor("_EmissionColor", new Color(1, .45f, .1f) * 5 * resto * resto);
        luz.intensity = 60 * resto * resto;
        if (k >= 1) Destroy(gameObject);
    }

    void OnDestroy() { Destroy(m); }
}
