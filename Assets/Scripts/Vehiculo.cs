using System.Collections.Generic;
using UnityEngine;

/// Conducción arcade: ayuda a cualquier invento con ruedas que dirigen para que se maneje como en un videojuego.
/// Actúa sobre todos los cuerpos del vehículo a la vez, como si fueran uno, para no forzar las uniones.
public class Vehiculo
{
    const float Aceleracion = 18, Frenada = 30, GiroLento = 3f, GiroRapido = 1.7f, RadioMinimo = 2.6f;

    public static bool Arcade
    {
        get => Forzado ?? PlayerPrefs.GetInt("conduccion_arcade", 1) == 1;
        set { PlayerPrefs.SetInt("conduccion_arcade", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// Solo para la autoprueba: no toca la preferencia guardada.
    public static bool? Forzado;

    public Rigidbody chasis;
    public readonly List<Rigidbody> cuerpos = new List<Rigidbody>();
    public readonly List<Pieza> ruedas = new List<Pieza>();
    public Vector3 frente;           // en ejes del chasis
    public float velocidadRueda;     // m/s que daría el motor por sí solo
    float volcado, enderezando;

    public float Maxima => Mathf.Max(20, velocidadRueda * 1.5f);
    /// Por cuánto hay que acelerar el giro de los motores para que no frenen al coche.
    public float FactorMotor => velocidadRueda > .1f ? Maxima / velocidadRueda : 1;

    static float GiroMaximo(float v) => Mathf.Min(v / RadioMinimo, Mathf.Lerp(GiroLento, GiroRapido, v / 35));

    /// Ángulo de las ruedas que corresponde a la curva que se está tomando.
    public float AnguloRuedas(float tope)
    {
        float v = chasis.linearVelocity.magnitude;
        return v < 2 ? tope : Mathf.Clamp(Mathf.Atan(2 * GiroMaximo(v) / v) * Mathf.Rad2Deg, 7, tope);
    }

    public virtual void Paso(float dt)
    {
        var up = chasis.transform.up;
        var fr = chasis.transform.TransformDirection(frente);
        var normal = Vector3.zero; int apoyadas = 0;
        foreach (var r in ruedas)
            if (Suelo(r, out var n)) { normal += n; apoyadas++; }
        bool suelo = apoyadas * 2 >= ruedas.Count && apoyadas > 0 && up.y > .3f;

        float gas = Entrada.Valor("avance"), volante = Entrada.Valor("giro");
        var vel = chasis.linearVelocity;
        float vf = Vector3.Dot(vel, fr);
        var dv = Vector3.zero;
        float giro;
        if (suelo)
        {
            normal.Normalize();
            var lado = Vector3.Cross(up, fr);
            dv -= lado * Vector3.Dot(vel, lado) * (1 - Mathf.Exp(-9 * dt));               // agarre lateral
            if (gas != 0 && vf * gas < Maxima)                                            // no frena si un cohete ya va más rápido
                dv += fr * Mathf.Clamp(Maxima * gas - vf, -1, 1) * (vf * gas < 0 ? Frenada : Aceleracion) * dt;
            else if (gas == 0 && Entrada.Valor("espacio") == 0)                           // al soltar, frena solo
                dv -= fr * Mathf.Clamp(vf, -10 * dt, 10 * dt);
            giro = volante * GiroMaximo(Mathf.Abs(vf)) * (vf < -.2f ? -1 : 1);
        }
        else { normal = Vector3.up; giro = volante * 1.6f; }                              // algo de control en el aire

        // Volcado y parado: salta y se endereza.
        volcado = up.y < .4f && vel.magnitude < 2.5f ? volcado + dt : 0;
        if (volcado > 1.2f) { dv += Vector3.up * 7; volcado = 0; enderezando = 1.3f; }
        enderezando -= dt;
        bool saltando = enderezando > 0 && !suelo;

        var w = chasis.angularVelocity;
        float wy = Vector3.Dot(w, up);
        var balanceo = w - up * wy;
        var eje = Vector3.Cross(up, normal);
        if (Vector3.Dot(up, normal) < 0) eje = eje.sqrMagnitude < .02f ? fr : eje.normalized;
        var dw = up * (giro - wy) * (1 - Mathf.Exp(-(suelo ? 14 : 6) * dt));
        if (saltando || suelo || up.y > .4f || !Tocando()) dw += eje * (saltando ? 90 : suelo ? 25 : 40) * dt - balanceo * (suelo ? 5 : 8) * dt;

        Aplicar(dv, dw);
    }

    /// Cambia la velocidad de todos los cuerpos como si fueran uno solo.
    protected void Aplicar(Vector3 dv, Vector3 dw)
    {
        var centro = chasis.worldCenterOfMass;
        foreach (var c in cuerpos)
        {
            if (!c) continue;
            c.AddForce(dv + Vector3.Cross(dw, c.worldCenterOfMass - centro), ForceMode.VelocityChange);
            c.AddTorque(dw, ForceMode.VelocityChange);
        }
    }

    bool Suelo(Pieza r, out Vector3 n)
    {
        n = Vector3.up;
        float radio = Mathf.Max(r.d.tam[0], r.d.tam[2]) / 2;
        return Rayo(r.transform.position, radio + .2f, out n);
    }

    bool Tocando() => Rayo(chasis.worldCenterOfMass, 1.2f, out _);

    /// Metros hasta lo primero que haya debajo y no sea del propio vehículo.
    protected float Distancia(Vector3 o, float largo)
    {
        float mejor = largo; int k = Physics.RaycastNonAlloc(o, Vector3.down, golpes, largo);
        for (int i = 0; i < k; i++) if (golpes[i].distance < mejor && !(golpes[i].rigidbody && cuerpos.Contains(golpes[i].rigidbody))) mejor = golpes[i].distance;
        return mejor;
    }

    static readonly RaycastHit[] golpes = new RaycastHit[16];
    protected bool Rayo(Vector3 o, float largo, out Vector3 normal)
    {
        normal = Vector3.up; float mejor = float.MaxValue;
        int k = Physics.RaycastNonAlloc(o, Vector3.down, golpes, largo);
        for (int i = 0; i < k; i++)
            if (golpes[i].distance < mejor && !(golpes[i].rigidbody && cuerpos.Contains(golpes[i].rigidbody))) { mejor = golpes[i].distance; normal = golpes[i].normal; }
        return mejor < float.MaxValue;
    }
}
