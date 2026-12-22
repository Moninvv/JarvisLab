using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Piezas hechas de varias partes. Todo se define en un cubo de lado 1 centrado en el origen, que luego se estira a las medidas
/// de la pieza. Para añadir una: un caso en Construir, y su nombre en Catalogo e Idioma.
public static class Formas
{
    /// color null = el de la pieza; "cristal" = transparente.
    public class Vista { public Mesh malla; public string color; public float brillo; public bool movil; }
    /// malla null = caja.
    public class Choque { public Mesh malla; public Vector3 centro, medida; }
    public class Forma { public List<Vista> vistas = new List<Vista>(); public List<Choque> choques = new List<Choque>(); public float volumen; }

    static readonly Dictionary<string, Forma> hechas = new Dictionary<string, Forma>();

    /// null si es una de las formas básicas, que resuelve Pieza.
    public static Forma De(string tipo)
    {
        if (hechas.TryGetValue(tipo, out var f)) return f;
        var o = new Obra();
        return hechas[tipo] = Construir(tipo, o) ? o.Terminar() : null;
    }

    const string Oscuro = "#2A2E34", Acero = "#8D98A3", Madera = "#8A5A30", Claro = "#E9EDF0";

    static bool Construir(string tipo, Obra o)
    {
        switch (tipo)
        {
            case "piramide":
            {
                Vector3 a = V(-.5f, -.5f, -.5f), b = V(.5f, -.5f, -.5f), c = V(.5f, -.5f, .5f), d = V(-.5f, -.5f, .5f), p = V(0, .5f, 0);
                o.Malla(Convexo(new[] { a, b, c, d }, new[] { a, b, p }, new[] { b, c, p }, new[] { c, d, p }, new[] { d, a, p })); break;
            }
            case "prisma": o.Malla(Extruir(V(-.5f, -.5f, 0), V(.5f, -.5f, 0), V(0, .5f, 0))); break;
            case "hexagono": o.Malla(Torno(6, 0, (0, -.5f), (.5f, -.5f), (.5f, .5f), (0, .5f))); break;
            case "cupula": Cupula(o, null); break;
            case "tubo": Aro(o, .36f, .5f, -.5f, .5f, null); break;
            case "anillo":
                o.Malla(Rosca(.44f, .06f, .5f), choca: false);
                o.Segmentos(16, .38f, .5f, -.4f, .4f); break;
            case "estrella":
                for (int i = 0; i < 5; i++)
                {
                    Vector3 R(float g, float r) => V(Mathf.Sin(g * Mathf.Deg2Rad) * r, Mathf.Cos(g * Mathf.Deg2Rad) * r, 0);
                    o.Malla(Extruir(V(0, 0, 0), R(i * 72 - 36, .22f), R(i * 72, .5f), R(i * 72 + 36, .22f)));
                }
                break;
            case "tabla":
                o.Caja(0, 0, 0, 1, 1, 1);
                foreach (var z in new[] { -.17f, .17f }) o.Caja(0, .5f, z, 1, .04f, .02f, Madera, false);
                break;
            case "muro":
                o.Caja(0, 0, 0, .985f, 1, .9f, "#B9B2A6", false);
                for (int f = 0; f < 6; f++)
                    for (int c = 0; c < 5; c++)
                    {
                        float y = -.5f + (f + .5f) / 6, x0 = -.5f + (c - (f % 2) * .5f) / 4, x1 = Mathf.Min(.5f, x0 + .25f); x0 = Mathf.Max(-.5f, x0);
                        if (x1 - x0 > .01f) o.Caja((x0 + x1) / 2, y, 0, x1 - x0 - .012f, 1 / 6f - .022f, 1, null, false);
                    }
                o.Choque(V(0, 0, 0), V(1, 1, 1)); break;
            case "viga": o.Caja(0, .43f, 0, 1, .14f, 1); o.Caja(0, -.43f, 0, 1, .14f, 1); o.Caja(0, 0, 0, .2f, .72f, 1); break;
            case "columna":
                o.Caja(0, -.46f, 0, 1, .08f, 1); o.Caja(0, .46f, 0, 1, .08f, 1);
                o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(.76f, .84f, .76f));
                for (int i = 0; i < 12; i++) o.Malla(Pieza.Cilindro(), Q(i * 30) * V(.37f, 0, 0), V(.08f, .84f, .08f), choca: false);
                break;
            case "arco":
                foreach (var s in new[] { -1, 1 }) o.Caja(s * .42f, -.25f, 0, .16f, .5f, 1);
                for (int i = 0; i < 12; i++)
                {
                    Vector3 R(int k, float r) => V(Mathf.Cos(k * 15 * Mathf.Deg2Rad) * r, Mathf.Sin(k * 15 * Mathf.Deg2Rad) * r, 0);
                    o.Malla(Extruir(R(i, .34f), R(i, .5f), R(i + 1, .5f), R(i + 1, .34f)));
                }
                break;
            case "escalera":
                for (int i = 0; i < 8; i++) o.Caja(0, -.5f + (i + 1) / 16f, -.5f + (i + .5f) / 8, 1, (i + 1) / 8f, 1 / 8f);
                break;
            case "ventana":
                foreach (var s in new[] { -1, 1 }) { o.Caja(s * .45f, 0, 0, .1f, 1, 1, null, false); o.Caja(0, s * .45f, 0, 1, .1f, 1, null, false); }
                o.Caja(0, 0, 0, .05f, .9f, .8f, null, false); o.Caja(0, 0, 0, .9f, .05f, .8f, null, false);
                o.Caja(0, 0, 0, .9f, .9f, .3f, "cristal", false);
                o.Choque(V(0, 0, 0), V(1, 1, 1)); o.volumen = .4f; break;
            case "puerta":
                o.Caja(0, 0, 0, 1, 1, .7f, null, false);
                foreach (var y in new[] { -.24f, .24f }) foreach (var x in new[] { -.23f, .23f }) o.Caja(x, y, 0, .34f, .38f, .95f, null, false);
                o.Malla(Bola(), V(.42f, 0, 0), V(.07f, .035f, 2.2f), color: "dorado", choca: false);
                o.Choque(V(0, 0, 0), V(1, 1, 1)); o.volumen = .7f; break;
            case "valla":
                foreach (var y in new[] { -.2f, .25f }) o.Caja(0, y, -.2f, 1, .1f, .4f, null, false);
                for (int i = 0; i < 7; i++)
                {
                    float x = -.45f + i * .15f;
                    o.Malla(Extruir(V(x - .04f, -.5f, 0), V(x - .04f, .4f, 0), V(x, .5f, 0), V(x + .04f, .4f, 0), V(x + .04f, -.5f, 0)), V(0, 0, .25f), V(1, 1, .5f), choca: false);
                }
                o.Choque(V(0, 0, 0), V(1, 1, 1)); o.volumen = .35f; break;
            case "todoterreno":   // el cilindro lo pone Pieza; aquí, los tacos y la llanta
                for (int i = 0; i < 18; i++) foreach (var s in new[] { -1, 1 })
                    o.Malla(Pieza.Primitiva(PrimitiveType.Cube), Q(i * 20 + (s > 0 ? 10 : 0)) * V(.485f, 0, 0) + V(0, s * .26f, 0), V(.05f, .42f, .09f), V(0, i * 20 + (s > 0 ? 10 : 0), 0), choca: false);
                o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(.5f, 1.04f, .5f), color: Acero, choca: false);
                o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(.2f, 1.12f, .2f), color: Oscuro, choca: false); break;
            case "cabina":
                Cupula(o, null);
                o.Malla(Pieza.Cilindro(), V(0, -.47f, 0), V(1, .06f, 1), color: Oscuro, choca: false);
                o.Caja(0, -.3f, -.05f, .4f, .3f, .2f, Oscuro, false); o.Caja(0, -.05f, -.17f, .4f, .5f, .07f, Oscuro, false);
                o.volumen = .3f; break;
            case "asiento":
                o.Caja(0, -.32f, .03f, 1, .22f, .94f); o.Caja(0, .06f, -.4f, .9f, .62f, .2f); o.Caja(0, .43f, -.4f, .5f, .14f, .18f);
                o.Caja(0, -.46f, 0, .8f, .08f, .8f, Oscuro, false); break;
            case "volante":
                o.Malla(Rosca(.44f, .06f, .5f), choca: false);
                foreach (var g in new[] { 0, 90, 180 }) o.Malla(Pieza.Primitiva(PrimitiveType.Cube), Q(g) * V(.22f, 0, 0), V(.44f, .4f, .1f), V(0, g, 0), Acero, false);
                o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(.24f, .8f, .24f), color: Acero, choca: false);
                o.Malla(Pieza.Cilindro(), ve: false); o.volumen = .25f; break;
            case "helice":
                for (int i = 0; i < 3; i++)
                    o.Malla(Pieza.Primitiva(PrimitiveType.Cube), Q(i * 120) * V(.27f, 0, 0), V(.46f, .22f, .11f), V(0, i * 120, 0), null, false, movil: true);
                o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(.14f, 1, .14f), color: Oscuro, choca: false, movil: true);
                o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(1, .5f, 1), ve: false); o.volumen = .08f; break;
            case "iman":        // herradura, pero choca y pesa como el bloque que siempre ha sido
                for (int i = 0; i < 10; i++)
                {
                    Vector3 R(int k, float r) => V(Mathf.Cos(k * 18 * Mathf.Deg2Rad) * r, -Mathf.Sin(k * 18 * Mathf.Deg2Rad) * r, 0);
                    o.Malla(Extruir(R(i, .2f), R(i, .5f), R(i + 1, .5f), R(i + 1, .2f)), V(0, 0, 0), V(1, 1, .7f), choca: false);
                }
                foreach (var s in new[] { -1, 1 }) { o.Caja(s * .35f, .13f, 0, .3f, .26f, .7f, null, false); o.Caja(s * .35f, .38f, 0, .3f, .24f, .7f, Claro, false); }
                o.Choque(V(0, 0, 0), V(1, 1, 1)); o.volumen = 1; break;
            case "flotador":
                o.Malla(Torno(32, 35, (0, -.3f), (.42f, -.3f), (.5f, 0), (.42f, .5f), (0, .5f)), choca: false);
                o.Malla(Torno(32, 35, (.2f, -.5f), (.36f, -.5f), (.36f, -.25f), (.2f, -.25f), (.2f, -.5f)), color: "cian", brillo: 3, choca: false);
                o.Malla(Pieza.Cilindro(), ve: false); o.volumen = .3f; break;
            case "trampolin":
                o.Malla(Torno(40, 35, (.42f, .2f), (.5f, .2f), (.5f, .5f), (.42f, .5f), (.42f, .2f)), choca: false);
                o.Malla(Pieza.Cilindro(), V(0, .4f, 0), V(.86f, .1f, .86f), color: Oscuro, choca: false);
                for (int i = 0; i < 6; i++) o.Malla(Pieza.Cilindro(), Q(i * 60) * V(.45f, 0, 0) + V(0, -.15f, 0), V(.05f, .7f, .05f), color: Acero, choca: false);
                o.Malla(Pieza.Cilindro(), ve: false); o.volumen = .1f; break;
            case "cinta":
                o.Caja(0, .05f, 0, .9f, .88f, 1, Oscuro, false);
                foreach (var s in new[] { -1, 1 }) o.Caja(s * .475f, 0, 0, .05f, .96f, 1, null, false);
                for (int i = 0; i < 5; i++) foreach (var s in new[] { -1, 1 })
                    o.Malla(Extruir(V(0, 0, 0), V(0, .05f, 0), V(s * .32f, -.02f, 0), V(s * .32f, -.07f, 0)), V(0, .495f, -.4f + i / 6f), V(1, 1, .02f), V(90, 0, 0), "amarillo", false, movil: true);
                o.Choque(V(0, 0, 0), V(1, 1, 1)); o.volumen = .4f; break;
            case "canon":
                o.Malla(Torno(32, 35, (.27f, -.2f), (.42f, -.2f), (.36f, .4f), (.46f, .42f), (.46f, .5f), (.27f, .5f), (.27f, -.2f)), choca: false);
                o.Malla(Torno(32, 60, (0, -.5f), (.3f, -.46f), (.48f, -.33f), (.5f, -.2f), (0, -.15f)), choca: false);
                o.Malla(Pieza.Cilindro(), V(0, .05f, 0), V(.84f, .05f, .84f), color: "dorado", choca: false);
                o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(.92f, 1, .92f), ve: false); o.volumen = .5f; break;
            case "explosivo":
                foreach (var x in new[] { -.25f, .25f }) foreach (var z in new[] { -.25f, .25f }) o.Malla(Pieza.Cilindro(), V(x, -.08f, z), V(.48f, .84f, .48f), choca: false);
                foreach (var y in new[] { -.28f, .12f }) o.Caja(0, y, 0, 1, .1f, 1, Oscuro, false);
                o.Malla(Pieza.Cilindro(), V(0, .4f, 0), V(.06f, .2f, .06f), color: Claro, choca: false);
                o.Malla(Bola(), V(0, .47f, 0), V(.1f, .06f, .1f), color: "naranja", brillo: 4, choca: false);
                o.Choque(V(0, -.08f, 0), V(1, .84f, 1)); break;
            case "engranaje":
                o.Malla(Torno(40, 35, (.13f, -.5f), (.4f, -.5f), (.4f, .5f), (.13f, .5f), (.13f, -.5f)), choca: false);
                o.Malla(Torno(16, 0, (0, -.5f), (.4f, -.5f), (.4f, .5f), (0, .5f)), ve: false);
                for (int i = 0; i < 12; i++)
                {
                    Vector3 R(float g, float r, float y) => Q(i * 30 + g) * V(r, y, 0);
                    var ab = new[] { R(-8, .37f, -.5f), R(-4.5f, .5f, -.5f), R(4.5f, .5f, -.5f), R(8, .37f, -.5f) }; var ar = ab.Select(p => p + Vector3.up).ToArray();
                    o.Malla(Prisma(ab, ar));
                }
                break;
            case "barril":
                o.Malla(Torno(36, 40, (0, -.5f), (.4f, -.5f), (.46f, -.25f), (.48f, 0), (.46f, .25f), (.4f, .5f), (0, .5f)), choca: false);
                foreach (var y in new[] { -.3f, .3f }) o.Malla(Pieza.Cilindro(), V(0, y, 0), V(.95f, .07f, .95f), color: Oscuro, choca: false);
                o.Malla(Torno(14, 0, (0, -.5f), (.4f, -.5f), (.48f, 0), (.4f, .5f), (0, .5f)), ve: false); break;
            case "caja":
                o.Caja(0, 0, 0, .93f, .93f, .93f, null, false);
                foreach (var s in new[] { -1, 1 }) foreach (var r in new[] { -1, 1 })
                { o.Caja(s * .45f, r * .45f, 0, .1f, .1f, 1, Madera, false); o.Caja(s * .45f, 0, r * .45f, .1f, 1, .1f, Madera, false); o.Caja(0, s * .45f, r * .45f, 1, .1f, .1f, Madera, false); }
                o.Choque(V(0, 0, 0), V(1, 1, 1)); o.volumen = .35f; break;
            case "trafico":
                o.Caja(0, -.46f, 0, 1, .08f, 1);
                o.Malla(Torno(32, 35, (0, -.42f), (.36f, -.42f), (.05f, .5f), (0, .5f)), choca: false);
                o.Malla(Torno(32, 35, (0, -.08f), (.26f, -.08f), (.19f, .13f), (0, .13f)), color: Claro, choca: false);
                o.Malla(Torno(12, 0, (0, -.42f), (.36f, -.42f), (.05f, .5f), (0, .5f)), ve: false); break;
            case "silla":
                o.Caja(0, -.05f, 0, 1, .07f, 1); o.Caja(0, .3f, -.45f, .9f, .4f, .08f);
                foreach (var x in new[] { -.43f, .43f }) { o.Caja(x, -.29f, .43f, .1f, .42f, .1f); o.Caja(x, 0, -.45f, .1f, 1, .1f); }
                break;
            case "mesa":
                o.Caja(0, .46f, 0, 1, .08f, 1);
                foreach (var x in new[] { -.44f, .44f }) foreach (var z in new[] { -.4f, .4f }) o.Caja(x, -.04f, z, .06f, .92f, .1f);
                break;
            case "arbol":
                o.Malla(Pieza.Cilindro(), V(0, -.36f, 0), V(.14f, .28f, .14f), color: Madera);
                for (int i = 0; i < 3; i++) o.Malla(Pieza.Cono(), V(0, -.05f + i * .2f, 0), V(1 - i * .24f, .4f - i * .05f, 1 - i * .24f), choca: false);
                o.Malla(Torno(12, 0, (0, -.25f), (.5f, -.25f), (0, .5f)), ve: false); o.volumen = .06f; break;
            case "bandera":
                o.Malla(Pieza.Cilindro(), V(-.47f, 0, 0), V(.05f, 1, 1), color: Acero);
                for (int i = 0; i < 6; i++) o.Caja(-.45f + (i + .5f) * .158f, .32f, Mathf.Sin(i * 1.1f) * .3f, .16f, .32f, .35f, null, false);
                o.volumen = .1f; break;
            case "diana":
                for (int i = 0; i < 5; i++) o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(1 - i * .2f, .6f + i * .1f, 1 - i * .2f), V(90, 0, 0), i % 2 == 0 ? null : Claro, false);
                o.Malla(Pieza.Cilindro(), V(0, 0, 0), V(1, 1, 1), V(90, 0, 0), ve: false); break;
            case "muneco":
                o.Malla(Bola(), V(0, .43f, 0), V(.4f, .14f, .68f), color: "#E3B28E", choca: false); o.Choque(V(0, .43f, 0), V(.34f, .13f, .6f));
                foreach (var x in new[] { -.08f, .08f }) o.Malla(Bola(), V(x, .44f, .31f), V(.05f, .017f, .08f), color: Oscuro, choca: false);
                o.Caja(0, .2f, 0, .6f, .32f, .6f);
                foreach (var s in new[] { -1, 1 })
                {
                    o.Caja(s * .4f, .26f, 0, .18f, .2f, .4f, null, false); o.Caja(s * .4f, .09f, 0, .16f, .16f, .36f, "#E3B28E", false);
                    o.Caja(s * .15f, -.24f, 0, .27f, .5f, .5f, "#2B3A55"); o.Caja(s * .15f, -.475f, .1f, .28f, .05f, .75f, Oscuro);
                }
                break;
            default: return false;
        }
        return true;
    }

    static void Cupula(Obra o, string color)
    {
        (float, float)[] Perfil(int n) => new[] { (0f, -.5f) }.Concat(Enumerable.Range(0, n + 1).Select(i => (i == n ? 0 : Mathf.Cos(i * Mathf.PI / 2 / n) * .5f, Mathf.Sin(i * Mathf.PI / 2 / n) - .5f))).ToArray();
        o.Malla(Torno(40, 40, Perfil(12)), color: color, choca: false);
        o.Malla(Torno(14, 0, Perfil(4)), ve: false);
    }

    static void Aro(Obra o, float ri, float re, float y0, float y1, string color)
    {
        o.Malla(Torno(40, 35, (ri, y0), (re, y0), (re, y1), (ri, y1), (ri, y0)), color: color, choca: false);
        o.Segmentos(16, ri, re, y0, y1);
    }

    // ---------- mallas ----------
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Quaternion Q(float grados) => Quaternion.Euler(0, grados, 0);
    static Mesh Bola() => Pieza.Primitiva(PrimitiveType.Sphere);

    /// Sólido de revolución alrededor de Y. El perfil (radio, altura) va por fuera de abajo arriba; si se cierra, queda hueco.
    static Mesh Torno(int n, float suavidad, params (float r, float y)[] perfil)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
            Vector3 P(float g, (float r, float y) q) => V(Mathf.Cos(g) * q.r, q.y, Mathf.Sin(g) * q.r);
            for (int k = 1; k < perfil.Length; k++)
            {
                var bajo = perfil[k - 1]; var alto = perfil[k];
                if (bajo.r == 0 && alto.r == 0) continue;
                if (alto.r == 0) Pieza.Cara(v, t, P(a, bajo), P(a, alto), P(b, bajo));
                else if (bajo.r == 0) Pieza.Cara(v, t, P(a, bajo), P(a, alto), P(b, alto));
                else Pieza.Cara(v, t, P(a, bajo), P(a, alto), P(b, alto), P(b, bajo));
            }
        }
        var m = Pieza.Malla(v, t);
        if (suavidad > 0) Suavizar(m, suavidad);
        return m;
    }

    static Mesh Rosca(float radio, float grosor, float alto) =>
        Torno(40, 60, Enumerable.Range(0, 17).Select(i => { float g = (i % 16) * Mathf.PI / 8 - Mathf.PI / 2; return (radio + Mathf.Cos(g) * grosor, Mathf.Sin(g) * alto); }).ToArray());

    /// Junta las caras que apenas cambian de ángulo para que se vean redondas.
    static void Suavizar(Mesh m, float grados)
    {
        var v = m.vertices; var n = m.normals; var r = new Vector3[n.Length]; float cos = Mathf.Cos(grados * Mathf.Deg2Rad);
        foreach (var g in Enumerable.Range(0, v.Length).GroupBy(i => Vector3Int.RoundToInt(v[i] * 10000)))
            foreach (var i in g) { var s = Vector3.zero; foreach (var j in g) if (Vector3.Dot(n[i], n[j]) > cos) s += n[j]; r[i] = s.normalized; }
        m.normals = r;
    }

    /// Polígono convexo del plano XY con grosor de -0,5 a 0,5 en Z.
    static Mesh Extruir(params Vector3[] p) => Prisma(p.Select(q => q - Vector3.forward * .5f).ToArray(), p.Select(q => q + Vector3.forward * .5f).ToArray());

    static Mesh Prisma(Vector3[] a, Vector3[] b)
    {
        var caras = new List<Vector3[]> { a, b };
        for (int i = 0; i < a.Length; i++) { int j = (i + 1) % a.Length; caras.Add(new[] { a[i], a[j], b[j], b[i] }); }
        return Convexo(caras.ToArray());
    }

    /// Cuerpo convexo: da la vuelta a las caras que miren hacia dentro.
    static Mesh Convexo(params Vector3[][] caras)
    {
        var todos = caras.SelectMany(c => c).ToList(); var centro = todos.Aggregate(Vector3.zero, (s, p) => s + p) / todos.Count;
        var v = new List<Vector3>(); var t = new List<int>();
        foreach (var c in caras)
        {
            var medio = c.Aggregate(Vector3.zero, (s, p) => s + p) / c.Length;
            Pieza.Cara(v, t, Vector3.Dot(Vector3.Cross(c[1] - c[0], c[2] - c[0]), medio - centro) < 0 ? c.Reverse().ToArray() : c);
        }
        return Pieza.Malla(v, t);
    }

    static float Volumen(Mesh m)
    {
        var v = m.vertices; var t = m.triangles; float s = 0;
        for (int i = 0; i < t.Length; i += 3) s += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])) / 6;
        return Mathf.Abs(s);
    }

    class Obra
    {
        class Trozo { public Mesh malla; public Matrix4x4 donde; public string color; public float brillo; public bool movil; }
        readonly List<Trozo> trozos = new List<Trozo>();
        readonly Forma f = new Forma();
        public float volumen;                 // parte del cubo que ocupa; 0 = se calcula con lo que choca

        public void Caja(float x, float y, float z, float sx, float sy, float sz, string color = null, bool choca = true) =>
            Malla(Pieza.Primitiva(PrimitiveType.Cube), V(x, y, z), V(sx, sy, sz), color: color, choca: choca);

        public void Malla(Mesh m, Vector3? pos = null, Vector3? esc = null, Vector3 rot = default, string color = null, bool choca = true, float brillo = 0, bool movil = false, bool ve = true)
        {
            var donde = Matrix4x4.TRS(pos ?? Vector3.zero, Quaternion.Euler(rot), esc ?? Vector3.one);
            if (ve) trozos.Add(new Trozo { malla = m, donde = donde, color = color, brillo = brillo, movil = movil });
            if (!choca && ve) return;
            if (m == Pieza.Primitiva(PrimitiveType.Cube) && rot == Vector3.zero) Choque(pos ?? Vector3.zero, esc ?? Vector3.one);
            else f.choques.Add(new Choque { malla = donde.isIdentity ? m : Unir(new[] { new CombineInstance { mesh = m, transform = donde } }) });
        }

        public void Choque(Vector3 centro, Vector3 medida) => f.choques.Add(new Choque { centro = centro, medida = medida });

        /// Un aro no es convexo: choca como una corona de cuñas.
        public void Segmentos(int n, float ri, float re, float y0, float y1)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 P(int k, float r, float y) => Q(k * 360f / n) * V(r, y, 0);
                f.choques.Add(new Choque { malla = Prisma(new[] { P(i, ri, y0), P(i, re, y0), P(i + 1, re, y0), P(i + 1, ri, y0) }, new[] { P(i, ri, y1), P(i, re, y1), P(i + 1, re, y1), P(i + 1, ri, y1) }) });
            }
        }

        static Mesh Unir(CombineInstance[] c) { var m = new Mesh(); m.CombineMeshes(c, true, true); m.RecalculateBounds(); return m; }

        public Forma Terminar()
        {
            foreach (var g in trozos.GroupBy(t => (t.color, t.brillo, t.movil)))
                f.vistas.Add(new Vista { color = g.Key.color, brillo = g.Key.brillo, movil = g.Key.movil, malla = Unir(g.Select(t => new CombineInstance { mesh = t.malla, transform = t.donde }).ToArray()) });
            f.volumen = volumen > 0 ? volumen : Mathf.Clamp(f.choques.Sum(c => c.malla ? Volumen(c.malla) : c.medida.x * c.medida.y * c.medida.z), .01f, 1);
            return f;
        }
    }
}
