using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Vuelo fácil: cualquier invento con alas y un propulsor vuela como en un videojuego.
/// Modo normal: Espacio es el motor, S levanta el morro y W lo baja; nunca entra en pérdida.
/// Modo vertical: Espacio sube, Q baja, W/S avanza y retrocede; sin tocar nada flota.
public class Avion : Vehiculo
{
    const float MaxNormal = 90, MaxVertical = 40, MinNormal = 22, Despegue = 18, Techo = 600, Borde = 2500;

    /// El modo elegido se conserva al parar y volver a simular.
    public static bool Vertical;
    public static string NombreModo => Vertical ? "vertical" : "normal"   /* igual en los dos idiomas */;

    class Pata { public Pieza p; public Vector3 local; public float sube; public bool oculta; }

    float alto, empuje;                       // del centro a la parte más baja; aceleración de los motores
    bool enVuelo; float rumbo, alabeo, cabeceo;
    Quaternion baseInversa;
    readonly List<Pieza> principales = new List<Pieza>(), elevadores = new List<Pieza>();
    readonly List<Pata> tren = new List<Pata>();
    bool trenFuera = true; float recogido;    // 0 = fuera, 1 = dentro

    public bool EnVuelo => enVuelo;
    public float Recogido => recogido;

    /// Hay que llamarlo con chasis, cuerpos, ruedas y frente ya puestos.
    public void Preparar(List<Pieza> suyas, bool yaVolando)
    {
        alto = Mathf.Max(.2f, chasis.worldCenterOfMass.y - suyas.Min(p => p.Limites().min.y));
        var motores = suyas.Where(p => Catalogo.EsMotor(p.d.tipo)).ToList();
        empuje = Mathf.Clamp(motores.Sum(p => Mathf.Abs(p.d.potencia)) / Mathf.Max(1, cuerpos.Sum(c => c.mass)), 12, 40);
        foreach (var m in motores) (chasis.transform.InverseTransformDirection(m.transform.up).y > .7f ? elevadores : principales).Add(m);
        baseInversa = Quaternion.Inverse(Quaternion.LookRotation(frente, Vector3.up));
        rumbo = Rumbo(); enVuelo = yaVolando && !Suelo();
        BuscarTren(suyas);
    }

    /// El tren son las ruedas y los soportes finos que tengan justo encima. Se esconden a la altura de la pieza que los lleva.
    void BuscarTren(List<Pieza> suyas)
    {
        var t = Taller.I;
        foreach (var r in ruedas)
        {
            var c = t.conexiones.FirstOrDefault(x => x.b == r.d.id && t.piezas[x.a].cuerpo == chasis);
            if (c == null) continue;
            float casco = t.piezas[c.a].transform.position.y, d = r.d.tam[0];
            void Poner(Pieza p) { if (p.transform.position.y < casco && !tren.Any(x => x.p == p)) tren.Add(new Pata { p = p, local = p.transform.localPosition, sube = casco - p.transform.position.y }); }
            Poner(r);
            foreach (var p in suyas)
            {
                if (p.cuerpo != chasis || p.d.tipo == "ala" || Catalogo.EsMotor(p.d.tipo)) continue;
                var b = p.Limites(); var h = p.transform.position - r.transform.position; float y = h.y; h.y = 0;
                if (y > 0 && h.magnitude < d * .6f && Mathf.Max(b.size.x, b.size.z) < d * .6f && b.min.y < r.transform.position.y + d * .8f) Poner(p);
            }
        }
    }

    Vector3 Plano()
    {
        var f = chasis.transform.TransformDirection(frente); f.y = 0;
        return f.sqrMagnitude < .01f ? Quaternion.Euler(0, rumbo, 0) * Vector3.forward : f.normalized;
    }
    float Rumbo() { var f = Plano(); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
    bool Suelo() => Rayo(chasis.worldCenterOfMass, alto + .25f, out _);
    /// Metros entre las ruedas (fuera) y lo que haya debajo.
    float Altura() => Mathf.Max(0, Distancia(chasis.worldCenterOfMass, 200) - alto);

    public override void Paso(float dt)
    {
        // Mandos según el modo
        float volante = Entrada.Valor("giro"), avance = Entrada.Valor("avance"), motor = Entrada.Valor("espacio"), abajo = Entrada.Valor("bajar");
        float subir = Vertical ? motor - abajo : -avance, gas = Vertical ? avance : motor - abajo;

        var vel = chasis.linearVelocity; var w = chasis.angularVelocity; var f = Plano(); var lado = Vector3.Cross(Vector3.up, f);
        float vf = Vector3.Dot(vel, f), altura = Altura();
        bool suelo = Suelo();
        if (Vertical ? subir > 0 : suelo && subir > 0 && vf > Despegue) enVuelo = true;
        else if (!suelo && (gas != 0 || subir != 0 || vf > Despegue)) enVuelo = true;
        else if (suelo && vel.y < .5f && subir <= 0) enVuelo = false;

        // El suelo mide 6 km: cerca del borde da la vuelta solo.
        var centro = chasis.worldCenterOfMass; var fuera = new Vector3(centro.x, 0, centro.z);
        if (enVuelo && fuera.magnitude > Borde && Vector3.Dot(f, fuera.normalized) > -.5f)
        {
            volante = Vector3.Dot(lado, -fuera) >= 0 ? 1 : -1;
            Constructor.I?.Avisar(Idioma.L("Fin del laboratorio: dando la vuelta", "Edge of the lab: turning around"));
        }

        float maxima = Vertical ? MaxVertical : MaxNormal, rapido = Mathf.Clamp01(Mathf.Abs(vf) / MaxNormal), meta, cambio;
        if (Vertical) { meta = gas > 0 ? maxima : gas < 0 ? -8 : 0; cambio = gas > 0 ? empuje : gas < 0 ? 30 : enVuelo ? 8 : 10; }
        else
        {
            // En el aire mantiene una velocidad mínima: sin motor planea, no se cae.
            meta = gas > 0 ? maxima : enVuelo ? MinNormal : 0;
            cambio = gas > 0 || enVuelo && vf < MinNormal ? empuje : gas < 0 ? 25 : enVuelo ? 4 : 10;
        }
        var dv = f * Mathf.Clamp(meta - vf, -cambio * dt, cambio * dt);
        dv -= lado * Vector3.Dot(vel, lado) * (1 - Mathf.Exp(-(enVuelo ? 4 : 9) * dt));

        Vector3 dw;
        if (enVuelo)
        {
            float vy = subir * (Vertical ? 10 + .25f * Mathf.Abs(vf) : Mathf.Max(10, .6f * vf));
            if (centro.y > Techo) vy = Mathf.Min(vy, 0);
            if (subir < 0)
            {
                vy = Mathf.Max(vy, -2 - altura * 1.2f);                                 // se posa suave
                if (recogido > .05f) vy = Mathf.Max(vy, -Mathf.Max(0, altura - 1) * 3);   // espera a que salga el tren
            }
            dv += Vector3.up * Mathf.Clamp(vy - vel.y, -40 * dt, 40 * dt) - Physics.gravity * dt;

            float giro = volante * Mathf.Lerp(1.7f, .9f, rapido);
            rumbo += giro * Mathf.Rad2Deg * dt;
            float real = Rumbo(); rumbo = real + Mathf.Clamp(Mathf.DeltaAngle(real, rumbo), -25, 25);
            float s = 1 - Mathf.Exp(-5 * dt), aire = Mathf.Clamp01(Mathf.Abs(vf) / 30);
            alabeo = Mathf.Lerp(alabeo, -volante * Mathf.Lerp(8, 55, aire), s);
            cabeceo = Mathf.Lerp(cabeceo, Mathf.Clamp(-Mathf.Atan2(vel.y, Mathf.Max(20, Mathf.Abs(vf))) * Mathf.Rad2Deg, -40, 40) * aire, s);
            var error = Quaternion.Euler(cabeceo, rumbo, alabeo) * baseInversa * Quaternion.Inverse(chasis.rotation);
            if (error.w < 0) error = new Quaternion(-error.x, -error.y, -error.z, -error.w);
            error.ToAngleAxis(out var ang, out var eje);
            var quiero = float.IsInfinity(eje.x) ? Vector3.zero : eje * Mathf.Min(ang * Mathf.Deg2Rad * 8, 5);
            dw = (quiero + Vector3.up * giro - w) * (1 - Mathf.Exp(-14 * dt));
        }
        else
        {
            rumbo = Rumbo(); alabeo = cabeceo = 0;
            float giro = suelo ? volante * Mathf.Clamp(vf / 4, -1, 1) * 1.2f : 0;
            dw = Vector3.up * (giro - w.y) * (1 - Mathf.Exp(-10 * dt));
        }
        Aplicar(dv, dw);

        foreach (var p in principales) p.llama = gas > 0 ? 1 : 0;
        foreach (var p in elevadores) p.llama = Vertical && enVuelo ? 1 : 0;
        MoverTren(altura, vel.y, dt);
    }

    // ---------- tren de aterrizaje ----------
    void MoverTren(float altura, float vy, float dt)
    {
        if (tren.Count == 0) return;
        if (!enVuelo || altura < 12 && vy < -.5f) trenFuera = true;
        else if (altura > 12 || altura > 2.5f && vy > 1) trenFuera = false;
        float antes = recogido;
        recogido = Mathf.MoveTowards(recogido, trenFuera ? 0 : 1, dt / .8f);
        // Recogido no choca con nada. Se excluye por capas porque desactivar el colisionador olvidaría con quién no debe chocar.
        if (antes < .05f != recogido < .05f) foreach (var x in tren) x.p.Chocar(recogido < .05f);
    }

    /// Coloca las piezas del tren según lo recogido que esté. Va en LateUpdate para seguir la pose interpolada.
    public void Dibujar()
    {
        float k = Mathf.SmoothStep(0, 1, recogido);
        foreach (var x in tren)
        {
            if (!x.p || !x.p.cuerpo) continue;
            x.p.transform.localPosition = x.local + x.p.cuerpo.transform.InverseTransformDirection(chasis.transform.up) * x.sube * k;
            bool ocultar = recogido > .98f;
            if (ocultar != x.oculta) { x.oculta = ocultar; x.p.Mostrar(!ocultar); }
        }
    }

    /// Deja las piezas como estaban en el diseño.
    public void Restaurar()
    {
        foreach (var x in tren)
        {
            if (!x.p) continue;
            x.p.transform.localPosition = x.local; x.p.Chocar(true); if (x.oculta) x.p.Mostrar(true);
        }
        tren.Clear();
    }
}
