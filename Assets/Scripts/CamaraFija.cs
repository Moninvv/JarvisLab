using System.Linq;
using UnityEngine;

/// Cámara enganchada a lo que se mueve en la simulación: viaja con ello, y el usuario la gira, aleja y desplaza alrededor.
/// En un vehículo gira también con su rumbo; en lo demás (un cohete que rota, una pelota) solo acompaña el movimiento.
public class CamaraFija
{
    const float DistMin = 1.5f, DistMax = 120;

    readonly Camera cam;
    public Rigidbody Objetivo { get; private set; }
    public bool Enganchada { get; private set; }
    Vector3 frente;                      // en ejes del cuerpo; cero si no tiene rumbo
    string clave;                        // a qué corresponde la vista guardada
    float radio = 1, rumbo;
    float giroX = 20, giroY, dist = 8;   // lo pedido (giroY es relativo al rumbo)
    Vector3 desp;                        // desplazamiento, en ejes del rumbo
    float distAct; Vector3 despAct; Quaternion resto = Quaternion.identity;   // lo que aún falta por suavizar

    public CamaraFija(Camera c) { cam = c; }

    public float Distancia => dist;
    public float DistanciaActual => distAct;
    Quaternion Rumbo => Quaternion.Euler(0, rumbo, 0);
    Quaternion Mirada => Quaternion.Euler(giroX, rumbo + giroY, 0);

    /// Engancha con la pieza dada o, si no sirve, con el vehículo o el cuerpo más pesado que se mueva.
    public bool Enganchar(Pieza preferida)
    {
        var t = Taller.I;
        var rb = preferida && preferida.cuerpo && !preferida.cuerpo.isKinematic ? preferida.cuerpo : null;
        var v = rb ? t.Vehiculos.FirstOrDefault(x => x.cuerpos.Contains(rb)) : t.Vehiculos.FirstOrDefault(x => x.chasis);
        if (v != null) rb = v.chasis;
        if (!rb) rb = t.piezas.Values.Where(p => p.cuerpo && !p.cuerpo.isKinematic).OrderByDescending(p => p.cuerpo.mass).Select(p => p.cuerpo).FirstOrDefault();
        if (!rb) return false;

        Objetivo = rb; Enganchada = true;
        // Con conducción realista no hay Vehiculo, pero un chasis con ruedas que dirigen también tiene rumbo.
        frente = v != null ? v.frente : t.conexiones.Any(c => c.giro != 0 && t.piezas[c.a].cuerpo == rb) ? Vector3.forward : Vector3.zero;
        rumbo = RumboReal();
        var ids = t.piezas.Values.Where(p => p.cuerpo == rb).Select(p => p.d.id).ToList();
        radio = Mathf.Max(.3f, t.Limites(ids).extents.magnitude);

        string k = t.nombre + "/" + rb.name;
        if (k != clave)
        {
            // Primera vez con este invento: se queda con el ángulo que hubiera, a una distancia razonable.
            clave = k;
            var mira = rb.transform.position - cam.transform.position;
            var e = Quaternion.LookRotation(mira.sqrMagnitude > .01f ? mira : Vector3.forward).eulerAngles;
            giroX = Mathf.Clamp(Mathf.DeltaAngle(0, e.x), 5, 80); giroY = Mathf.DeltaAngle(rumbo, e.y);
            dist = Mathf.Clamp(mira.magnitude, radio * 2.5f + 1, radio * 6 + 4);
            desp = Vector3.zero;
        }
        Continuar();
        return true;
    }

    /// Parte de donde esté la cámara ahora, para que no dé un salto.
    public void Continuar()
    {
        if (!Objetivo) return;
        var c = cam.transform;
        distAct = dist;
        despAct = Quaternion.Inverse(Rumbo) * (c.position + Mirada * Vector3.forward * distAct - Objetivo.transform.position);
        resto = Quaternion.Inverse(Mirada) * c.rotation;
    }

    /// La próxima vez parte de lo que se esté viendo, no de la vista guardada.
    public void Olvidar() => clave = null;

    public void Soltar()
    {
        Objetivo = null; Enganchada = false;
    }

    public void Girar(float dx, float dy) { giroY = Mathf.DeltaAngle(0, giroY + dx); giroX = Mathf.Clamp(giroX - dy, -30, 89); }
    public void Zoom(float pasos) => dist = Mathf.Clamp(dist * Mathf.Pow(.88f, pasos), DistMin, DistMax);
    /// Desplaza la vista en ejes de la cámara (x derecha, y arriba, z adelante), en proporción a la distancia.
    public void Mover(Vector3 m)
    {
        var plano = Quaternion.Euler(0, rumbo + giroY, 0);
        desp = Vector3.ClampMagnitude(desp + Quaternion.Inverse(Rumbo) * (plano * m) * dist, 60);
    }

    /// Detrás del vehículo (o donde estuviera, si no tiene rumbo) y con el invento centrado.
    public void Centrar()
    {
        desp = Vector3.zero; giroX = 20; dist = Mathf.Clamp(radio * 3 + 3, DistMin, DistMax);
        if (frente != Vector3.zero) giroY = 0;
    }

    float RumboReal()
    {
        if (frente == Vector3.zero) return 0;
        var f = Objetivo.transform.TransformDirection(frente); f.y = 0;
        return f.sqrMagnitude < .05f ? rumbo : Quaternion.LookRotation(f).eulerAngles.y;   // de morro al cielo no hay rumbo
    }

    public void Paso(float dt)
    {
        rumbo = Mathf.LerpAngle(rumbo, RumboReal(), 1 - Mathf.Exp(-6 * dt));
        float s = 1 - Mathf.Exp(-9 * dt);
        distAct = Mathf.Lerp(distAct, dist, s); despAct = Vector3.Lerp(despAct, desp, s);
        resto = Quaternion.Slerp(resto, Quaternion.identity, s);
        // La posición del objetivo no se suaviza (ya viene interpolada): así no se queda atrás a ninguna velocidad.
        var p = Objetivo.transform.position + Rumbo * despAct - Mirada * Vector3.forward * distAct;
        p.y = Mathf.Max(p.y, .3f);
        cam.transform.SetPositionAndRotation(p, Mirada * resto);
    }
}
