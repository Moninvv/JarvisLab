using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// El laboratorio: contiene el invento, lo simula y lo guarda.
/// Mientras se construye no hay Rigidbodies. Al simular, las piezas unidas con "fijo" irrompible
/// se funden en un solo cuerpo (mucho más estable que cadenas de FixedJoint) y se crean las uniones.
public class Taller : MonoBehaviour
{
    public static Taller I { get; private set; }

    public readonly Dictionary<string, Pieza> piezas = new Dictionary<string, Pieza>();
    public readonly List<ConexionDatos> conexiones = new List<ConexionDatos>();
    public string nombre;
    static string SinNombre => Idioma.L("invento", "invention");
    /// Invento guardado que está montado ahora; null si lo del taller no viene de ningún archivo.
    public string Abierto { get; private set; }
    public bool Simulando { get; private set; }
    public float TiempoSim { get; private set; }
    public int Rotas { get; private set; }

    class Union { public ConexionDatos d; public Joint j; public LineRenderer linea; public float fase; }
    class Direccion { public ConexionDatos d; public HingeJoint j; public Rigidbody chasis; public float angulo; }
    readonly List<Vehiculo> vehiculos = new List<Vehiculo>();
    public IReadOnlyList<Vehiculo> Vehiculos => vehiculos;
    readonly List<Direccion> direcciones = new List<Direccion>();
    readonly List<(Collider, Collider)> sinChoque = new List<(Collider, Collider)>();
    readonly List<Union> uniones = new List<Union>();
    readonly List<GameObject> cuerpos = new List<GameObject>();
    readonly Stack<string> historial = new Stack<string>();

    public static string Carpeta => Path.Combine(Application.persistentDataPath, "inventos");

    void Awake()
    {
        I = this; nombre = SinNombre;
        Time.fixedDeltaTime = .01f;
        Physics.defaultSolverIterations = 20;
        Physics.defaultSolverVelocityIterations = 8;
        Directory.CreateDirectory(Carpeta);
    }

    // ---------- edición ----------
    public InventoDatos Exportar() => Vec.Clonar(new InventoDatos { nombre = nombre, piezas = piezas.Values.Select(p => p.d).ToList(), conexiones = conexiones });

    public void Recordar(InventoDatos previo = null)
    {
        historial.Push(JsonConvert.SerializeObject(previo ?? Exportar()));
    }

    public bool Deshacer()
    {
        if (historial.Count == 0) return false;
        Detener();
        var abierto = Abierto;
        Reemplazar(JsonConvert.DeserializeObject<InventoDatos>(historial.Pop()));
        if (abierto == nombre) Abierto = abierto;
        return true;
    }

    void Reemplazar(InventoDatos inv)
    {
        Vaciar();
        nombre = inv.nombre;
        Agregar(inv, Vector3.zero, new List<string>());
    }

    void Vaciar()
    {
        Detener();
        foreach (var p in piezas.Values) Destroy(p.gameObject);
        piezas.Clear(); conexiones.Clear(); Abierto = null;
    }

    public void Limpiar() { Detener(); Recordar(); Vaciar(); nombre = Libre(Carpeta, SinNombre); }

    /// Lo último añadido con AgregarAlLado o Cargar.
    public List<string> Recientes { get; private set; } = new List<string>();

    /// Añade un invento independiente sin tocar lo que ya hay: si su sitio está ocupado, se corre a la derecha. Devuelve cuánto.
    public Vector3 AgregarAlLado(InventoDatos inv, List<string> avisos)
    {
        const float hueco = 1.5f;
        var otras = piezas.Values.Select(p => p.Limites()).ToList();
        Recientes = Agregar(inv, Vector3.zero, avisos);
        if (otras.Count == 0 || Recientes.Count == 0) return Vector3.zero;
        // El taller ya no es solo el invento que estaba abierto: guardar no debe pisar su archivo.
        Abierto = null; nombre = Libre(Carpeta, SinNombre);
        var b = Limites(Recientes); var mover = Vector3.zero;
        for (int i = 0; i <= otras.Count; i++)
        {
            var zona = b; zona.center += mover; zona.Expand(new Vector3(hueco * 2 - .02f, 100, hueco * 2 - .02f));
            var choca = otras.Where(o => o.Intersects(zona)).ToList();
            if (choca.Count == 0) break;
            mover.x = Mathf.Ceil((choca.Max(o => o.max.x) + hueco - b.min.x) * 2) / 2;
        }
        if (mover != Vector3.zero) Transformar(new HashSet<string>(Recientes), Vector3.zero, Quaternion.identity, mover);
        return mover;
    }

    /// Añade piezas y conexiones. Devuelve los ids finales; "avisos" explica todo lo corregido o descartado.
    public List<string> Agregar(InventoDatos inv, Vector3 mover, List<string> avisos)
    {
        Detener();
        var mapa = new Dictionary<string, string>();
        foreach (var origen in inv.piezas ?? new List<PiezaDatos>())
        {
            if (piezas.Count >= 600) { avisos.Add("Límite de 600 piezas alcanzado."); break; }
            var d = Vec.Clonar(origen);
            string pedido = string.IsNullOrEmpty(d.id) ? d.tipo : d.id;
            string id = pedido;
            for (int n = 2; piezas.ContainsKey(id); n++) id = pedido + "_" + n;
            d.id = id;
            if (!Validar(d, avisos)) continue;
            if (id != pedido && !string.IsNullOrEmpty(origen.id)) avisos.Add($"'{pedido}' ya existía; la nueva se llama '{id}'.");
            mapa[pedido] = id;
            d.pos = (d.pos.V() + mover).A();
            piezas[id] = Pieza.Crear(d, transform);
            var lim = piezas[id].Limites();
            if (lim.min.y < -.05f) avisos.Add($"'{id}' atraviesa el suelo: su punto más bajo está en y={lim.min.y:0.00}.");
        }
        foreach (var o in inv.conexiones ?? new List<ConexionDatos>())
        {
            var c = Vec.Clonar(o);
            if (c.a != null && mapa.TryGetValue(c.a, out var na)) c.a = na;
            if (c.b != null && mapa.TryGetValue(c.b, out var nb)) c.b = nb;
            if (Vec.Valido(c.punto)) c.punto = (c.punto.V() + mover).A(); else c.punto = null;
            string error = Conectar(c);
            if (error != null) avisos.Add(error);
        }
        return mapa.Values.ToList();
    }

    public static bool Validar(PiezaDatos d, List<string> avisos)
    {
        d.tipo = (d.tipo ?? "").ToLowerInvariant();
        if (!Catalogo.Tipos.Contains(d.tipo)) { avisos.Add($"Tipo de pieza desconocido: '{d.tipo}'."); return false; }
        if (!Vec.Valido(d.pos) || !Vec.Valido(d.rot) || !Vec.Valido(d.tam)) { avisos.Add($"'{d.id}': pos, rot y tam deben ser [x,y,z] con números válidos."); return false; }
        d.tam = d.tam.V().A().Select(x => Mathf.Clamp(Mathf.Abs(x), .05f, 100f)).ToArray();
        d.material = (d.material ?? "").ToLowerInvariant();
        if (!Catalogo.Materiales.ContainsKey(d.material)) { avisos.Add($"'{d.id}': material '{d.material}' desconocido, uso madera."); d.material = "madera"; }
        if (!Catalogo.Controles.Contains(d.control)) { avisos.Add($"'{d.id}': control '{d.control}' desconocido, uso siempre."); d.control = "siempre"; }
        d.potencia = Mathf.Clamp(d.potencia, -1e6f, 1e6f);
        return true;
    }

    /// Devuelve null si va bien, o el motivo del fallo.
    public string Conectar(ConexionDatos c)
    {
        Detener();
        if (c.a == null || !piezas.ContainsKey(c.a)) return $"Conexión descartada: no existe la pieza '{c.a}'.";
        if (c.b == null || !piezas.ContainsKey(c.b)) return $"Conexión descartada: no existe la pieza '{c.b}'.";
        if (c.a == c.b) return $"Conexión descartada: '{c.a}' no puede unirse a sí misma.";
        c.tipo = (c.tipo ?? "").ToLowerInvariant();
        if (!Catalogo.TiposConexion.Contains(c.tipo)) return $"Conexión descartada: tipo '{c.tipo}' desconocido.";
        if (!Catalogo.Controles.Contains(c.control)) c.control = "siempre";
        if (!Vec.Valido(c.eje) || c.eje.V().sqrMagnitude < .0001f) c.eje = null;
        if (!Vec.Valido(c.punto)) c.punto = null;
        c.giro = c.tipo == "motor" || c.tipo == "bisagra" ? Mathf.Clamp(c.giro, -45, 45) : 0;
        conexiones.RemoveAll(x => x.a == c.a && x.b == c.b || x.a == c.b && x.b == c.a);
        conexiones.Add(c);
        return null;
    }

    public void Borrar(string id)
    {
        Detener();
        if (!piezas.TryGetValue(id, out var p)) return;
        Destroy(p.gameObject);
        piezas.Remove(id);
        conexiones.RemoveAll(c => c.a == id || c.b == id);
    }

    /// Todas las piezas unidas, directa o indirectamente, a la dada.
    public HashSet<string> Conjunto(string id)
    {
        var r = new HashSet<string> { id };
        for (bool cambio = true; cambio;)
        {
            cambio = false;
            foreach (var c in conexiones)
                if (r.Contains(c.a) != r.Contains(c.b)) { r.Add(c.a); r.Add(c.b); cambio = true; }
        }
        return r;
    }

    /// Mueve y gira un conjunto entero alrededor de un pivote, con sus puntos y ejes de unión.
    public void Transformar(HashSet<string> ids, Vector3 pivote, Quaternion giro, Vector3 mover)
    {
        foreach (var id in ids)
        {
            var p = piezas[id];
            p.d.pos = (pivote + giro * (p.d.pos.V() - pivote) + mover).A();
            p.d.rot = (giro * Quaternion.Euler(p.d.rot.V())).eulerAngles.A();
            p.transform.SetPositionAndRotation(p.d.pos.V(), Quaternion.Euler(p.d.rot.V()));
        }
        foreach (var c in conexiones.Where(c => ids.Contains(c.a) && ids.Contains(c.b)))
        {
            if (c.punto != null) c.punto = (pivote + giro * (c.punto.V() - pivote) + mover).A();
            if (c.eje != null) c.eje = (giro * c.eje.V()).A();
        }
    }

    // ---------- edición con el gizmo ----------
    public class Estado { public Dictionary<string, PiezaDatos> piezas; public List<ConexionDatos> conexiones; }

    public Estado Capturar() => new Estado { piezas = piezas.ToDictionary(p => p.Key, p => p.Value.d.Copia()), conexiones = conexiones.Select(c => c.Copia()).ToList() };

    /// Devuelve los datos al estado capturado (sin redibujar: lo hace la operación que venga después).
    public void Fijar(Estado e, HashSet<string> ids)
    {
        foreach (var id in ids) piezas[id].d = e.piezas[id].Copia();
        conexiones.Clear(); conexiones.AddRange(e.conexiones.Select(c => c.Copia()));
    }

    /// Agranda un conjunto entero y ajusta pesos y fuerzas para que siga comportándose igual. Devuelve el factor aplicado.
    public float Escalar(HashSet<string> ids, Vector3 pivote, float f)
    {
        foreach (var id in ids) foreach (var m in piezas[id].d.tam) f = Mathf.Clamp(f, .05f / m, 100f / m);
        float f3 = f * f * f;
        foreach (var id in ids)
        {
            var d = piezas[id].d;
            d.pos = (pivote + (d.pos.V() - pivote) * f).A();
            d.tam = (d.tam.V() * f).A();
            d.masa *= f3;
            d.potencia *= d.tipo == "luz" ? f * f : d.tipo == "estabilizador" ? f3 * f : d.tipo == "trampolin" || d.tipo == "cinta" || d.tipo == "canon" ? Mathf.Sqrt(f) : f3;   // estas tres son velocidades
            piezas[id].Rehacer();
        }
        foreach (var c in conexiones.Where(c => ids.Contains(c.a) && ids.Contains(c.b)))
        {
            if (c.punto != null) c.punto = (pivote + (c.punto.V() - pivote) * f).A();
            c.fuerza *= c.tipo == "motor" ? f3 * f : f3;       // par: además crece el brazo
            c.resistencia *= f3; c.recorrido *= f;
        }
        return f;
    }

    /// Cambia una medida tirando de una cara: la opuesta no se mueve. Las ruedas crecen desde su eje.
    public void Estirar(string id, int k, float valor)
    {
        var p = piezas[id]; var d = p.d; float antes = d.tam[k], volumen = p.Volumen;
        valor = Mathf.Clamp(valor, .05f, 100);
        bool esfera = d.tipo == "esfera" || d.tipo == "globo" || d.tipo == "luz", redonda = Catalogo.EsRueda(d.tipo) || d.tipo == "capsula";
        if (d.tipo == "capsula" && k == 1) valor = Mathf.Max(valor, d.tam[0]);
        d.tam[k] = valor;
        if (esfera) d.tam[0] = d.tam[1] = d.tam[2] = valor;
        else if (redonda && k != 1) d.tam[0] = d.tam[2] = valor;
        if (!Catalogo.EsRueda(d.tipo))
        {
            var eje = Quaternion.Euler(d.rot.V()) * (k == 0 ? Vector3.right : k == 1 ? Vector3.up : Vector3.forward);
            d.pos = (d.pos.V() + eje * (valor - antes) / 2).A();
        }
        if (d.masa > 0) d.masa *= p.Volumen / volumen;
        p.Rehacer();
    }

    /// Si un cambio ha hundido algo, sube todo lo unido. "antes" evita mover lo que ya estaba enterrado a propósito.
    public void SacarDelSuelo(string id, float antes = 0) => SacarDelSuelo(Conjunto(id), antes);
    public void SacarDelSuelo(HashSet<string> ids, float antes)
    {
        float falta = Mathf.Min(0, antes) - Limites(ids).min.y;
        if (falta > .001f) Transformar(ids, Vector3.zero, Quaternion.identity, Vector3.up * falta);
    }

    public Vector3 EjeDe(ConexionDatos c)
    {
        if (c.eje != null) return c.eje.V().normalized;
        var b = piezas[c.b].d;
        if (c.tipo == "piston") return Vector3.up;
        var e = Catalogo.GiraEnY(b.tipo) ? Quaternion.Euler(b.rot.V()) * Vector3.up : Vector3.right;
        // Mismo signo en ruedas izquierdas y derechas: así un motor positivo siempre avanza hacia +Z.
        float s = Mathf.Abs(e.x) > .5f ? e.x : Mathf.Abs(e.y) > .5f ? e.y : e.z;
        return s < 0 ? -e : e;
    }

    // ---------- simulación ----------
    static bool EsMando(string c) => c == "avance" || c == "giro" || c == "izquierda" || c == "derecha";
    /// ¿Hay algo que se maneje con las flechas?
    public bool Conducible => conexiones.Any(c => c.giro != 0 || (c.tipo == "motor" || c.tipo == "piston") && EsMando(c.control)) || piezas.Values.Any(p => p.d.tipo == "ala" || Catalogo.EsActivo(p.d.tipo) && EsMando(p.d.control));

    public void Simular()
    {
        if (Simulando || piezas.Count == 0) return;
        var padre = piezas.Keys.ToDictionary(k => k, k => k);
        string Raiz(string x) { while (padre[x] != x) x = padre[x] = padre[padre[x]]; return x; }
        foreach (var c in conexiones) if (c.tipo == "fijo" && c.resistencia <= 0) padre[Raiz(c.a)] = Raiz(c.b);

        foreach (var g in piezas.Values.GroupBy(p => Raiz(p.d.id)).Select(g => g.ToList()))
        {
            float m = g.Sum(p => p.Masa);
            var cm = Vector3.zero;
            foreach (var p in g) cm += p.transform.position * p.Masa / m;
            var go = new GameObject("cuerpo " + g[0].d.id);
            go.transform.SetParent(transform, false);
            go.transform.position = cm;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var inercia = Vector3.zero;
            foreach (var p in g)
            {
                p.transform.SetParent(go.transform, true);
                p.cuerpo = rb;
                var s = p.d.tam.V(); var r = p.transform.position - cm; float pm = p.Masa;
                var local = new Vector3(s.y * s.y + s.z * s.z, s.x * s.x + s.z * s.z, s.x * s.x + s.y * s.y) * pm / 12;
                var ejes = new[] { p.transform.right, p.transform.up, p.transform.forward };
                for (int k = 0; k < 3; k++)
                {
                    for (int e = 0; e < 3; e++) inercia[k] += local[e] * ejes[e][k] * ejes[e][k];
                    inercia[k] += pm * (r.sqrMagnitude - r[k] * r[k]);
                }
            }
            rb.mass = m;
            rb.automaticCenterOfMass = false; rb.centerOfMass = Vector3.zero;
            rb.automaticInertiaTensor = false; rb.inertiaTensorRotation = Quaternion.identity;
            rb.inertiaTensor = Vector3.Max(inercia, Vector3.one * .0005f);
            rb.maxAngularVelocity = 100;
            rb.linearDamping = .02f; rb.angularDamping = .05f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.isKinematic = g.Any(p => p.d.anclada);
            if (!rb.isKinematic) rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            cuerpos.Add(go);
        }
        Physics.SyncTransforms();
        foreach (var c in conexiones)
            if (c.tipo == "motor" || c.tipo == "bisagra")
                foreach (var p in new[] { piezas[c.a], piezas[c.b] })
                    if (Mathf.Abs(Vector3.Dot(p.transform.up, EjeDe(c))) > .95f) p.Rodadura(true);
        foreach (var c in conexiones) CrearUnion(c);
        Rotas = 0; TiempoSim = 0;
        ArmarVehiculos();
        Simulando = true;
    }

    void CrearUnion(ConexionDatos c)
    {
        Pieza a = piezas[c.a], b = piezas[c.b];
        if (a.cuerpo == b.cuerpo) return;
        var go = b.cuerpo.gameObject;
        var punto = c.punto != null ? c.punto.V() : b.transform.position;
        var eje = EjeDe(c);
        Joint j;
        switch (c.tipo)
        {
            case "bisagra":
            case "motor":
                var h = go.AddComponent<HingeJoint>();
                h.axis = go.transform.InverseTransformDirection(eje);
                if (c.max > c.min) { h.limits = new JointLimits { min = c.min, max = c.max }; h.useLimits = true; }
                h.useMotor = c.tipo == "motor";
                j = h; break;
            case "resorte":
            case "cuerda":
                var s = go.AddComponent<SpringJoint>();
                s.autoConfigureConnectedAnchor = false;
                float largo = Vector3.Distance(a.transform.position, b.transform.position);
                bool cuerda = c.tipo == "cuerda";
                float mr = Mathf.Min(a.cuerpo.isKinematic ? 1e6f : a.cuerpo.mass, b.cuerpo.isKinematic ? 1e6f : b.cuerpo.mass);
                s.spring = cuerda ? mr * 4000 : c.fuerza;
                s.damper = cuerda ? mr * 40 : 2 * .15f * Mathf.Sqrt(Mathf.Max(0, c.fuerza) * mr);
                s.minDistance = cuerda ? 0 : largo; s.maxDistance = largo; s.tolerance = .001f;
                j = s; break;
            case "piston":
                var p = go.AddComponent<ConfigurableJoint>();
                p.axis = go.transform.InverseTransformDirection(eje);
                p.secondaryAxis = go.transform.InverseTransformDirection(Vector3.Cross(eje, Mathf.Abs(eje.y) < .9f ? Vector3.up : Vector3.right));
                p.xMotion = ConfigurableJointMotion.Free;
                p.yMotion = p.zMotion = ConfigurableJointMotion.Locked;
                p.angularXMotion = p.angularYMotion = p.angularZMotion = ConfigurableJointMotion.Locked;
                p.xDrive = new JointDrive { positionSpring = Mathf.Max(1, c.fuerza) * 20, positionDamper = Mathf.Max(1, c.fuerza), maximumForce = Mathf.Max(1, c.fuerza) };
                j = p; break;
            default: j = go.AddComponent<FixedJoint>(); break;
        }
        j.connectedBody = c.giro != 0 && j is HingeJoint ? Mangueta(c, a.cuerpo, b.cuerpo, eje, punto) : a.cuerpo;
        if (j is SpringJoint)
        {
            j.anchor = go.transform.InverseTransformPoint(b.transform.position);
            j.connectedAnchor = a.cuerpo.transform.InverseTransformPoint(a.transform.position);
            j.enableCollision = true;
        }
        else j.anchor = go.transform.InverseTransformPoint(punto);
        if (c.resistencia > 0) { j.breakForce = c.resistencia; j.breakTorque = c.resistencia; }

        var u = new Union { d = c, j = j };
        if (j is SpringJoint)
        {
            u.linea = new GameObject("cuerda").AddComponent<LineRenderer>();
            u.linea.transform.SetParent(transform, false);
            u.linea.sharedMaterial = Resources.Load<Material>("Linea");
            u.linea.startWidth = u.linea.endWidth = .04f;
            u.linea.startColor = u.linea.endColor = c.tipo == "cuerda" ? new Color(.8f, .7f, .5f) : new Color(.6f, 1f, .7f);
        }
        uniones.Add(u);
    }

    /// Dirección: entre el chasis y la rueda va un cuerpo que gira sobre el eje vertical, como en un coche real.
    Rigidbody Mangueta(ConexionDatos c, Rigidbody chasis, Rigidbody rueda, Vector3 eje, Vector3 punto)
    {
        var vertical = Vector3.ProjectOnPlane(Vector3.up, eje);
        if (vertical.sqrMagnitude < .01f) return chasis;
        var go = new GameObject("mangueta " + c.b);
        go.transform.SetParent(transform, false);
        go.transform.position = punto;
        cuerpos.Add(go);
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = Mathf.Max(rueda.mass * .5f, .1f);
        rb.automaticInertiaTensor = false; rb.inertiaTensorRotation = Quaternion.identity;
        rb.inertiaTensor = Vector3.one * Mathf.Max(.0005f, Mathf.Max(rueda.inertiaTensor.x, rueda.inertiaTensor.y, rueda.inertiaTensor.z));
        rb.maxAngularVelocity = 100;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var h = go.AddComponent<HingeJoint>();
        h.axis = vertical.normalized; h.anchor = Vector3.zero;
        h.connectedBody = chasis;
        h.useSpring = true;
        float k = (chasis.isKinematic ? rueda.mass : chasis.mass + rueda.mass) * 100;
        h.spring = new JointSpring { spring = k, damper = k * .08f, targetPosition = 0 };
        direcciones.Add(new Direccion { d = c, j = h, chasis = chasis });
        // La rueda ya no está unida directamente al chasis: hay que evitar que choquen al girar.
        foreach (var x in chasis.GetComponentsInChildren<Collider>())
            foreach (var y in rueda.GetComponentsInChildren<Collider>())
            { Physics.IgnoreCollision(x, y, true); sinChoque.Add((x, y)); }
        return rb;
    }

    /// Un vehículo es todo lo unido a un chasis con ruedas que dirigen, salvo lo que cuelgue de cuerdas o resortes.
    void ArmarVehiculos()
    {
        foreach (var a in vehiculos.OfType<Avion>()) a.Restaurar();
        vehiculos.Clear();
        ArmarAviones();
        if (!Vehiculo.Arcade) return;
        foreach (var x in direcciones)
        {
            if (!x.j || vehiculos.Any(k => k.cuerpos.Contains(x.chasis))) continue;   // incluye los aviones
            var v = new Vehiculo { chasis = x.chasis };
            Unidos(v);
            if (v.cuerpos.Any(b => b.isKinematic)) continue;     // sujeto al mundo: no es un vehículo
            v.ruedas.AddRange(piezas.Values.Where(p => Catalogo.EsRueda(p.d.tipo) && v.cuerpos.Contains(p.cuerpo)));
            if (v.ruedas.Count == 0) continue;
            var motor = uniones.FirstOrDefault(u => u.j && u.d.tipo == "motor" && u.d.control == "avance" && v.cuerpos.Contains(piezas[u.d.b].cuerpo));
            var tam = motor != null ? piezas[motor.d.b].d.tam : null;
            if (motor != null) v.velocidadRueda = Mathf.Abs(motor.d.velocidad) / 60 * Mathf.PI * Mathf.Max(tam[0], tam[2]);
            v.frente = Vector3.Cross(EjeDe((motor ?? uniones.First(u => u.d == x.d)).d), Vector3.up).normalized * (motor != null && motor.d.velocidad < 0 ? -1 : 1);
            if (v.frente.sqrMagnitude > .5f) vehiculos.Add(v);
        }
    }

    /// Reúne en v.cuerpos todo lo que va articulado con su chasis.
    void Unidos(Vehiculo v)
    {
        v.cuerpos.Add(v.chasis);
        for (int i = 0; i < v.cuerpos.Count; i++)
            foreach (var j in uniones.Where(u => u.j && !(u.j is SpringJoint)).Select(u => u.j).Concat(direcciones.Where(q => q.j).Select(q => (Joint)q.j)))
            {
                var p = j.GetComponent<Rigidbody>(); var q = j.connectedBody;
                if (p == v.cuerpos[i] && q && !v.cuerpos.Contains(q)) v.cuerpos.Add(q);
                if (q == v.cuerpos[i] && !v.cuerpos.Contains(p)) v.cuerpos.Add(p);
            }
    }

    /// Cuerpos articulados con este, contándolo a él.
    public List<Rigidbody> Juntos(Rigidbody r) { var v = new Vehiculo { chasis = r }; Unidos(v); return v.cuerpos; }

    /// Lo que vuela o flota sin ser coche ni avión (cohete, helicóptero, globo...): solo sirve para que la cámara lo siga.
    public Vehiculo Volador(out float talla)
    {
        talla = 1;
        var r = piezas.Values.Where(p => p.cuerpo && !p.cuerpo.isKinematic && (Catalogo.EsMotor(p.d.tipo) || p.d.tipo == "flotador") && p.d.control != "apagado").Select(p => p.cuerpo).OrderByDescending(c => c.mass).FirstOrDefault();
        if (!r) return null;
        var v = new Vehiculo { chasis = r, frente = Quaternion.Inverse(r.rotation) * Vector3.forward };
        Unidos(v);
        if (v.cuerpos.Any(c => c.isKinematic)) return null;
        talla = Mathf.Clamp(Limites(piezas.Values.Where(p => p.cuerpo == r).Select(p => p.d.id).ToList()).extents.magnitude / 2.6f, 1, 2.5f);
        return v;
    }

    /// Algo que solo existe mientras se simula (balas).
    public void Suelto(GameObject go, float segundos) { go.transform.SetParent(transform, true); cuerpos.Add(go); Destroy(go, segundos); }

    /// Un avión es un cuerpo con alas y algún propulsor. El morro es hacia donde miran las alas.
    void ArmarAviones()
    {
        foreach (var p in piezas.Values) p.pilotada = false;
        foreach (var g in piezas.Values.Where(p => p.d.tipo == "ala" && p.cuerpo && !p.cuerpo.isKinematic).GroupBy(p => p.cuerpo).OrderByDescending(g => g.Key.mass).ToList())
        {
            if (vehiculos.Any(k => k.cuerpos.Contains(g.Key))) continue;
            var v = new Avion { chasis = g.Key };
            Unidos(v);
            var suyas = piezas.Values.Where(p => v.cuerpos.Contains(p.cuerpo)).ToList();
            var motores = suyas.Where(p => Catalogo.EsMotor(p.d.tipo)).ToList();
            if (motores.Count == 0 || v.cuerpos.Any(b => b.isKinematic)) continue;
            var f = Vector3.zero; foreach (var a in g) f += g.Key.transform.InverseTransformDirection(a.transform.forward);
            f.y = 0; if (f.sqrMagnitude < .01f) continue;
            v.frente = f.normalized;
            v.ruedas.AddRange(suyas.Where(p => Catalogo.EsRueda(p.d.tipo)));
            // El vuelo lo lleva Avion: los motores solo ponen la llama, para que no descompensen.
            foreach (var p in suyas) p.pilotada = Catalogo.EsMotor(p.d.tipo) || p.d.tipo == "estabilizador";
            v.Preparar(suyas, TiempoSim > .05f);
            vehiculos.Add(v);
        }
        Entrada.Avion = vehiculos.Count > 0;
    }

    void Dirigir()
    {
        float volante = Entrada.Valor("giro");
        foreach (var x in direcciones)
        {
            if (!x.j) continue;
            var v = x.chasis.linearVelocity; v.y = 0;
            // A más velocidad, menos ángulo: el máximo que el agarre aguanta sin derrapar ni volcar.
            float tope = Mathf.Min(Mathf.Abs(x.d.giro), Mathf.Atan(14f / Mathf.Max(.1f, v.sqrMagnitude)) * Mathf.Rad2Deg);
            var arcade = vehiculos.Find(k => k.chasis == x.chasis);
            if (arcade != null) tope = arcade.AnguloRuedas(Mathf.Abs(x.d.giro));
            x.angulo = Mathf.MoveTowards(x.angulo, volante * tope * Mathf.Sign(x.d.giro), (arcade != null ? 280 : 110) * Time.fixedDeltaTime);
            var s = x.j.spring; s.targetPosition = x.angulo; x.j.spring = s;
            if (volante != 0) x.chasis.WakeUp();
        }
    }

    void FixedUpdate()
    {
        if (!Simulando) return;
        TiempoSim += Time.fixedDeltaTime;
        Dirigir();
        foreach (var x in vehiculos) x.Paso(Time.fixedDeltaTime);
        int rotasAntes = Rotas;
        float volante = direcciones.Count > 0 ? Mathf.Abs(Entrada.Valor("giro")) : 0;
        for (int i = uniones.Count - 1; i >= 0; i--)
        {
            var u = uniones[i];
            if (!u.j) { Rotas++; if (u.linea) Destroy(u.linea.gameObject); uniones.RemoveAt(i); continue; }
            if (u.d.tipo == "motor")
            {
                float v = Entrada.Valor(u.d.control);
                // rpm -> grados/s. Sin entrada el motor frena suavemente.
                ((HingeJoint)u.j).motor = new JointMotor { targetVelocity = u.d.velocidad * 6 * v * (u.d.control == "avance" ? vehiculos.Find(k => k.cuerpos.Contains(piezas[u.d.b].cuerpo))?.FactorMotor ?? 1 : 1), force = Mathf.Abs(u.d.fuerza) * (v == 0 && u.d.control != "apagado" ? .3f : Mathf.Abs(v))
                    // En curva, las ruedas que no dirigen aflojan para no arrastrar el coche recto (hace de diferencial).
                    * (u.d.giro == 0 && u.d.control == "avance" ? 1 - .8f * volante : 1) };
                if (v != 0) u.j.GetComponent<Rigidbody>().WakeUp();
            }
            else if (u.d.tipo == "piston")
            {
                float v = Entrada.Valor(u.d.control);
                float s = u.d.control == "siempre" ? .5f - .5f * Mathf.Cos(TiempoSim * u.d.velocidad / 60 * 2 * Mathf.PI)
                    : u.fase = Mathf.MoveTowards(u.fase, v, Mathf.Max(1, Mathf.Abs(u.d.velocidad)) / 30 * Time.fixedDeltaTime);   // con mando va a su ritmo, sin golpes
                // targetPosition tiene signo contrario al desplazamiento del cuerpo.
                ((ConfigurableJoint)u.j).targetPosition = new Vector3(-u.d.recorrido * s, 0, 0);
                u.j.GetComponent<Rigidbody>().WakeUp();
            }
        }
        if (Rotas != rotasAntes) ArmarVehiculos();
    }

    void LateUpdate()
    {
        foreach (var x in vehiculos) (x as Avion)?.Dibujar();
        foreach (var u in uniones)
            if (u.linea && u.j)
            {
                u.linea.SetPosition(0, piezas[u.d.a].transform.position);
                u.linea.SetPosition(1, piezas[u.d.b].transform.position);
            }
    }

    public void Detener()
    {
        if (!Simulando) return;
        Simulando = false;
        foreach (var a in vehiculos.OfType<Avion>()) a.Restaurar();
        foreach (var p in piezas.Values)
        {
            p.transform.SetParent(transform, false);
            p.cuerpo = null; p.pilotada = false; p.Reposo();
            p.Rodadura(false);
            p.transform.SetPositionAndRotation(p.d.pos.V(), Quaternion.Euler(p.d.rot.V()));
        }
        foreach (var u in uniones) if (u.linea) Destroy(u.linea.gameObject);
        uniones.Clear(); direcciones.Clear(); vehiculos.Clear(); Entrada.Avion = false;
        foreach (var (x, y) in sinChoque) if (x && y) Physics.IgnoreCollision(x, y, false);
        sinChoque.Clear();
        // Desactivar antes: Destroy es diferido y los cuerpos seguirían existiendo este frame.
        foreach (var c in cuerpos) if (c) { c.SetActive(false); Destroy(c); }
        cuerpos.Clear();
        Physics.SyncTransforms();
    }

    public Bounds Limites(IEnumerable<string> ids = null)
    {
        Bounds b = default; bool hay = false;
        foreach (var id in ids ?? piezas.Keys.ToList())
        {
            if (!piezas.TryGetValue(id, out var p)) continue;
            var l = p.Limites();
            if (!hay) { b = l; hay = true; } else b.Encapsulate(l);
        }
        return b;
    }

    // ---------- archivos ----------
    static string Ruta(string n)
    {
        foreach (var ch in Path.GetInvalidFileNameChars()) n = n.Replace(ch, '_');
        n = n.Trim(' ', '.');
        return Path.Combine(Carpeta, (n.Length == 0 ? SinNombre : n) + ".json");
    }

    /// Guarda el taller. No pisa otro invento con el mismo nombre: solo se sobrescribe el que está abierto. Devuelve cómo quedó.
    public string Guardar(string n)
    {
        if (File.Exists(Ruta(n)) && Abierto != n) n = Libre(Carpeta, Path.GetFileNameWithoutExtension(Ruta(n)));
        nombre = n;
        File.WriteAllText(Ruta(n), JsonConvert.SerializeObject(Exportar(), Formatting.Indented));
        Abierto = n;
        return n;
    }

    /// Abre un invento guardado. Si el taller ya tiene cosas, lo pone al lado.
    public bool Cargar(string n)
    {
        if (!File.Exists(Ruta(n))) return false;
        InventoDatos inv;
        try { inv = JsonConvert.DeserializeObject<InventoDatos>(File.ReadAllText(Ruta(n))); }
        catch (Exception e) { Debug.LogWarning("Archivo dañado: " + e.Message); return false; }
        if (inv == null || piezas.Count + (inv.piezas?.Count ?? 0) > 600) return false;
        bool vacio = piezas.Count == 0;
        Detener(); Recordar(); AgregarAlLado(inv, new List<string>());
        if (vacio) nombre = Abierto = n;
        return true;
    }

    /// Sin abrirlo: para la foto.
    public static InventoDatos Leer(string n) => JsonConvert.DeserializeObject<InventoDatos>(File.ReadAllText(Ruta(n)));
    public static long Fecha(string n) => File.GetLastWriteTimeUtc(Ruta(n)).Ticks;

    static string Papelera => Path.Combine(Carpeta, "papelera");
    static string Apartado(string n) => Path.Combine(Papelera, n + ".json");

    /// Primer nombre sin usar en esa carpeta: "x", "x (2)", "x (3)"...
    static string Libre(string dir, string n)
    {
        string r = n;
        for (int i = 2; File.Exists(Path.Combine(dir, r + ".json")); i++) r = $"{n} ({i})";
        return r;
    }

    /// Manda un invento guardado a la papelera y, si es el que está montado, lo quita del taller (Ctrl+Z lo devuelve).
    /// Devuelve su nombre en la papelera, o null si no existía.
    public string BorrarGuardado(string n)
    {
        if (!File.Exists(Ruta(n))) return null;
        Directory.CreateDirectory(Papelera);
        string a = Libre(Papelera, Path.GetFileNameWithoutExtension(Ruta(n)));
        File.Move(Ruta(n), Apartado(a));
        if (Abierto == n) Limpiar();
        return a;
    }

    /// Lo devuelve a la lista sin pisar otro del mismo nombre. Devuelve cómo ha quedado.
    public static string Recuperar(string n)
    {
        if (!File.Exists(Apartado(n))) return null;
        string r = Libre(Carpeta, n);
        File.Move(Apartado(n), Path.Combine(Carpeta, r + ".json"));
        return r;
    }

    public static void Eliminar(string n) => File.Delete(Apartado(n));

    public static List<string> EnPapelera() => !Directory.Exists(Papelera) ? new List<string>() : Directory.GetFiles(Papelera, "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x).ToList();

    public static List<string> Guardados() => Directory.GetFiles(Carpeta, "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x).ToList();
}
