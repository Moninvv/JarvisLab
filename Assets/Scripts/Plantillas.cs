using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Idioma;

/// Inventos de ejemplo. Sirven de punto de partida y para comprobar la física.
public static partial class Plantillas
{
    public static readonly (string es, string en, string[] nombres)[] Grupos =
    {
        ("PARA CONDUCIR", "TO DRIVE", new[] { "coche", "camion", "monster", "carreras", "buggy", "tanque", "montacargas", "robot", "salto" }),
        ("PARA VOLAR", "TO FLY", new[] { "F-35", "avioneta", "nave", "helicoptero", "cohete", "dron", "ovni", "aerodeslizador", "aerostatico" }),
        ("MÁQUINAS", "MACHINES", new[] { "grua", "ascensor", "noria", "carrusel", "molino", "fabrica", "engranajes", "piston", "catapulta" }),
        ("PARA DESTRUIR", "TO DESTROY", new[] { "castillo", "demolicion", "dinamita", "torre" }),
        ("JUEGOS Y OTROS", "GAMES AND MORE", new[] { "bolos", "domino", "canicas", "trampolines", "balancin", "columpio", "pendulo", "puente", "casa" }),
    };
    public static readonly string[] Nombres = Grupos.SelectMany(g => g.nombres).ToArray();

    /// Cómo se usa, en una frase.
    public static string Pista(string n)
    {
        switch (n)
        {
            case "coche": case "camion": case "monster": case "carreras": case "buggy": case "robot": case "aerodeslizador":
                return L("Simula y condúcelo con WASD o las flechas.", "Press Simulate and drive it with WASD or the arrow keys.");
            case "salto": return L("Simula y mantén W para saltar por el aro.", "Press Simulate and hold W to jump through the ring.");
            case "tanque": return L("Simula, condúcelo con WASD y dispara con Espacio.", "Press Simulate, drive with WASD and fire with Space.");
            case "montacargas": return L("Simula, condúcelo con WASD y sube la carga con Espacio.", "Press Simulate, drive with WASD and lift the load with Space.");
            case "F-35": case "avioneta": case "nave": return L("Simula y mantén Espacio para coger carrera; con S sube y con W baja. La R cambia al modo vertical.", "Press Simulate and hold Space to speed up; S climbs and W dives. R switches to vertical mode.");
            case "cohete": case "dron": return L("Simula y mantén Espacio para despegar.", "Press Simulate and hold Space to take off.");
            case "helicoptero": case "ovni": return L("Simula y mantén Espacio para subir; muévete con WASD.", "Press Simulate and hold Space to go up; move with WASD.");
            case "aerostatico": return L("Simula y mantén Espacio para subir.", "Press Simulate and hold Space to rise.");
            case "grua": return L("Simula, gira con A y D, y mantén Espacio para encender el imán.", "Press Simulate, turn with A and D, and hold Space to switch on the magnet.");
            case "ascensor": return L("Simula y mantén Espacio para subir.", "Press Simulate and hold Space to go up.");
            case "castillo": return L("Simula y dispara con Espacio.", "Press Simulate and fire with Space.");
            case "dinamita": return L("Simula y pulsa Espacio para que explote.", "Press Simulate and hit Space to blow it up.");
            default: return L("Pulsa Simular para verlo en acción.", "Press Simulate to see it in action.");
        }
    }

    public static InventoDatos Crear(string n)
    {
        var i = new InventoDatos { nombre = n };
        switch (n)
        {
            case "coche": Coche(i); break;
            case "catapulta": Catapulta(i); break;
            case "cohete": Cohete(i); break;
            case "dron": Dron(i); break;
            case "puente": Puente(i); break;
            case "domino": Domino(i); break;
            case "pendulo": Pendulo(i); break;
            case "torre": Torre(i); break;
            case "piston": Piston(i); break;
            case "F-35": Avion(i); break;
            default: if (!Vehiculos(i, n) && !Maquinas(i, n)) return null; break;
        }
        if (n == "casa" || n == "molino" || n == "engranajes") MediaVuelta(i);
        return i;
    }

    /// Los que se miran de frente dan la cara a la cámara, que está en -Z.
    public static bool DeCara(string n) => n == "casa" || n == "molino" || n == "engranajes" || n == "castillo" || n == "bolos";

    static void MediaVuelta(InventoDatos i)
    {
        var q = Quaternion.Euler(0, 180, 0);
        foreach (var p in i.piezas) { p.pos = (q * p.pos.V()).A(); p.rot = (q * Quaternion.Euler(p.rot.V())).eulerAngles.A(); }
        foreach (var c in i.conexiones) { if (c.punto != null) c.punto = (q * c.punto.V()).A(); if (c.eje != null) c.eje = (q * c.eje.V()).A(); }
    }

    static PiezaDatos P(InventoDatos i, string id, string tipo, Vector3 pos, Vector3 tam, string mat = null, string color = null, Vector3 rot = default, bool anclada = false)
    {
        var p = Catalogo.Nueva(tipo);
        p.id = id; p.pos = pos.A(); p.tam = tam.A(); p.rot = rot.A(); p.anclada = anclada;
        if (mat != null) p.material = mat;
        if (color != null) p.color = color;
        i.piezas.Add(p);
        return p;
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    /// Pieza soldada a otra.
    static PiezaDatos U(InventoDatos i, string a, string id, string tipo, Vector3 pos, Vector3 tam, string mat = null, string color = null, Vector3 rot = default, float masa = 0)
    {
        var p = P(i, id, tipo, pos, tam, mat, color, rot);
        if (masa > 0) p.masa = masa;
        C(i, a, id);
        return p;
    }

    /// Ruedas a los dos lados: las de delante tiran y dirigen.
    static void Rodar(InventoDatos i, string chasis, float x, float diam, float ancho, float[] delante, float[] detras, float rpm = 250, string tipo = "rueda", float masa = 30)
    {
        int n = 0;
        foreach (var z in delante.Concat(detras))
        {
            foreach (var s in new[] { -1, 1 })
            {
                string id = "rueda" + n + (s < 0 ? "i" : "d");
                P(i, id, tipo, V(s * x, diam / 2, z), V(diam, ancho, diam), null, null, V(0, 0, 90)).masa = masa;
                var m = C(i, chasis, id, n < delante.Length ? "motor" : "bisagra");
                m.velocidad = rpm; m.fuerza = 1500; m.control = "avance";
                if (n < delante.Length) m.giro = 32;
            }
            n++;
        }
    }

    static void Faros(InventoDatos i, string a, float x, float y, float z, float tam = .18f)
    {
        foreach (var s in new[] { -1, 1 }) U(i, a, "faro_" + (s < 0 ? "i" : "d"), "luz", V(s * x, y, z), Vector3.one * tam, null, "amarillo").potencia = 4;
    }

    /// Centro de masas, para colocar motores sin que descompensen.
    static Vector3 Centro(InventoDatos i)
    {
        float m = 0; var c = Vector3.zero;
        foreach (var p in i.piezas) { m += p.masa; c += p.pos.V() * p.masa; }
        return c / m;
    }

    static ConexionDatos C(InventoDatos i, string a, string b, string tipo = "fijo")
    {
        var c = new ConexionDatos { a = a, b = b, tipo = tipo };
        i.conexiones.Add(c);
        return c;
    }

    /// Inspirado en el F-35B, a escala 0,6. Morro hacia +Z.
    static void Avion(InventoDatos i)
    {
        const string gris = "#7E8893", claro = "#929CA6", oscuro = "#2E3238";
        var tumbado = new Vector3(90, 0, 0);       // eje Y local hacia +Z
        PiezaDatos F(string id, string tipo, Vector3 pos, Vector3 tam, string color, float masa, Vector3 rot = default)
        {
            var p = P(i, id, tipo, pos, tam, "plastico", color, rot); p.masa = masa;
            if (id != "fuselaje") C(i, "fuselaje", id);
            return p;
        }
        F("fuselaje", "cubo", new Vector3(0, 1.5f, -.6f), new Vector3(1.9f, .72f, 5.2f), gris, 2400);
        F("cuello", "cilindro", new Vector3(0, 1.5f, 2.45f), new Vector3(1.2f, 1.7f, .8f), gris, 300, tumbado);
        F("morro", "cono", new Vector3(0, 1.5f, 4.25f), new Vector3(1.2f, 1.9f, .8f), claro, 120, tumbado);
        F("sensor", "esfera", new Vector3(0, 1.14f, 3.05f), Vector3.one * .24f, "#1B2A44", 5);
        F("cabina", "capsula", new Vector3(0, 1.77f, 2.2f), new Vector3(.74f, 2.3f, .74f), "#6B5320", 80, tumbado);
        F("lomo", "capsula", new Vector3(0, 1.66f, -.4f), new Vector3(1.05f, 4.2f, 1.05f), gris, 150, tumbado);
        F("tobera", "cilindro", new Vector3(0, 1.5f, -3.6f), new Vector3(1, 1.1f, 1), "#4A4F56", 100, tumbado);
        var m = F("motor", "propulsor", new Vector3(0, 1.5f, -4.3f), new Vector3(.82f, .5f, .82f), oscuro, 150, tumbado); m.potencia = 110000; m.control = "avance";
        foreach (var (id, z) in new[] { ("elevador_f", 1.1f), ("elevador_t", -2.3f) })
        { m = F(id, "propulsor", new Vector3(0, 1.08f, z), new Vector3(.62f, .22f, .62f), oscuro, 60); m.potencia = 20000; m.control = "espacio"; }
        foreach (var s in new[] { -1, 1 })
        {
            string l = s < 0 ? "_i" : "_d"; var espejo = new Vector3(0, 0, s < 0 ? 180 : 0);
            F("toma" + l, "cubo", new Vector3(s * .92f, 1.5f, .75f), new Vector3(.56f, .66f, 2.9f), gris, 90);
            F("entrada" + l, "cubo", new Vector3(s * .94f, 1.5f, 2.2f), new Vector3(.42f, .5f, .06f), oscuro, 5);
            F("hombro" + l, "ala", new Vector3(s * .86f, 1.72f, 2.45f), new Vector3(.62f, .16f, 1.5f), gris, 15, espejo);
            F("ala" + l, "ala", new Vector3(s * 2.15f, 1.6f, -.7f), new Vector3(2.3f, .14f, 3.4f), claro, 180, espejo);
            F("larguero" + l, "cubo", new Vector3(s * .8f, 1.48f, -3.6f), new Vector3(.42f, .36f, 1.7f), gris, 60);
            F("timon" + l, "ala", new Vector3(s * 1.7f, 1.48f, -3.8f), new Vector3(1.5f, .1f, 1.7f), claro, 40, espejo);
            F("deriva" + l, "ala", new Vector3(s * 1.1f, 2.3f, -3), new Vector3(1.6f, .1f, 1.8f), claro, 40, new Vector3(0, 0, s < 0 ? 110 : 70));
            F("pata" + l, "cubo", new Vector3(s * .8f, .87f, -1.7f), new Vector3(.12f, .55f, .12f), oscuro, 20);
            var luz = F("luz" + l, "luz", new Vector3(s * 3.3f, 1.6f, -1.55f), Vector3.one * .12f, s < 0 ? "rojo" : "verde", 1); luz.potencia = 2;
        }
        F("pata_f", "cubo", new Vector3(0, .87f, 2.5f), new Vector3(.1f, .55f, .1f), oscuro, 20);
        foreach (var (id, x, z) in new[] { ("rueda_f", 0f, 2.5f), ("rueda_i", -.8f, -1.7f), ("rueda_d", .8f, -1.7f) })
        {
            P(i, id, "rueda", new Vector3(x, .3f, z), new Vector3(.6f, .2f, .6f), null, null, new Vector3(0, 0, 90)).masa = 25;
            var c = C(i, "fuselaje", id, "bisagra"); if (id == "rueda_f") c.giro = 35;
        }
    }

    static void Coche(InventoDatos i)
    {
        P(i, "chasis", "cubo", new Vector3(0, .7f, 0), new Vector3(1.5f, .25f, 3), "madera", "rojo");
        P(i, "cabina", "cubo", new Vector3(0, 1.1f, -.3f), new Vector3(1.2f, .55f, 1.3f), "plastico", "blanco");
        P(i, "faro_i", "luz", new Vector3(-.5f, .75f, 1.6f), Vector3.one * .2f, null, "amarillo");
        P(i, "faro_d", "luz", new Vector3(.5f, .75f, 1.6f), Vector3.one * .2f, null, "amarillo");
        C(i, "chasis", "cabina"); C(i, "chasis", "faro_i"); C(i, "chasis", "faro_d");
        foreach (var lado in new[] { -1, 1 })
            foreach (var z in new[] { -1f, 1f })
            {
                string id = "rueda_" + (lado < 0 ? "i" : "d") + (z < 0 ? "t" : "f");
                P(i, id, "rueda", new Vector3(lado * 1.1f, .4f, z), new Vector3(.8f, .3f, .8f), null, null, new Vector3(0, 0, 90));
                var m = C(i, "chasis", id, z > 0 ? "motor" : "bisagra");
                m.velocidad = 200; m.fuerza = 900; m.control = "avance";
                if (z > 0) m.giro = 32;
            }
    }

    static void Catapulta(InventoDatos i)
    {
        P(i, "base", "cubo", new Vector3(0, .1f, 0), new Vector3(1.8f, .2f, 2.5f), "madera", null, default, true);
        foreach (var s in new[] { -1, 1 })
        {
            P(i, "poste" + s, "cubo", new Vector3(s * .7f, 1.2f, 0), new Vector3(.2f, 2, .3f), "madera", null, default, true);
            C(i, "base", "poste" + s);
        }
        var g = Quaternion.Euler(-30, 0, 0); var pivote = new Vector3(0, 2, 0); var rot = new Vector3(-30, 0, 0);
        Vector3 L(float y, float z) => pivote + g * new Vector3(0, y, z);
        P(i, "brazo", "cubo", L(0, -1.1f), new Vector3(.3f, .15f, 4.2f), "madera", "marron", rot);
        P(i, "contrapeso", "cubo", L(0, 1.1f), new Vector3(.8f, .8f, .8f), "piedra", null, rot);
        P(i, "tope", "cubo", L(.25f, -3.15f), new Vector3(.5f, .5f, .1f), "madera", null, rot);
        P(i, "proyectil", "esfera", L(.3f, -2.9f), Vector3.one * .4f, "piedra", "naranja");
        C(i, "brazo", "contrapeso"); C(i, "brazo", "tope");
        var h = C(i, "poste1", "brazo", "bisagra");
        h.punto = pivote.A(); h.eje = new[] { 1f, 0, 0 }; h.min = -5; h.max = 80;
    }

    static void Cohete(InventoDatos i)
    {
        P(i, "fuselaje", "cilindro", new Vector3(0, 2, 0), new Vector3(.7f, 2.4f, .7f), "plastico", "blanco");
        P(i, "punta", "capsula", new Vector3(0, 3.2f, 0), new Vector3(.66f, 1.2f, .66f), "plastico", "rojo");
        P(i, "giro", "estabilizador", new Vector3(0, 2.4f, 0), new Vector3(.75f, .2f, .75f));
        P(i, "motor", "propulsor", new Vector3(0, .55f, 0), new Vector3(.5f, .5f, .5f)).potencia = 14000;
        C(i, "fuselaje", "punta"); C(i, "fuselaje", "giro"); C(i, "fuselaje", "motor");
        for (int k = 0; k < 4; k++)
        {
            var q = Quaternion.Euler(0, 90 * k, 0);
            P(i, "aleta" + k, "cubo", q * new Vector3(0, 0, .55f) + Vector3.up * .7f, new Vector3(.08f, 1.4f, .5f), "plastico", "rojo", new Vector3(0, 90 * k, 0));
            C(i, "fuselaje", "aleta" + k);
        }
    }

    static void Dron(InventoDatos i)
    {
        P(i, "nucleo", "cubo", new Vector3(0, .5f, 0), new Vector3(.7f, .2f, .7f), "plastico", "negro");
        P(i, "giro", "estabilizador", new Vector3(0, .7f, 0), new Vector3(.4f, .15f, .4f)).masa = 5;
        C(i, "nucleo", "giro");
        for (int k = 0; k < 4; k++)
        {
            var q = Quaternion.Euler(0, 45 + 90 * k, 0);
            P(i, "brazo" + k, "cubo", q * new Vector3(0, 0, .7f) + Vector3.up * .5f, new Vector3(.1f, .1f, .9f), "plastico", "gris", new Vector3(0, 45 + 90 * k, 0));
            var m = P(i, "helice" + k, "propulsor", q * new Vector3(0, 0, 1.2f) + Vector3.up * .5f, new Vector3(.35f, .3f, .35f), "plastico", "cian");
            m.potencia = 250; m.masa = 5;
            P(i, "pata" + k, "cubo", q * new Vector3(0, 0, .9f) + Vector3.up * .25f, new Vector3(.06f, .45f, .06f), "plastico", "gris");
            C(i, "nucleo", "brazo" + k); C(i, "brazo" + k, "helice" + k); C(i, "brazo" + k, "pata" + k);
        }
    }

    static void Puente(InventoDatos i)
    {
        P(i, "pilar_a", "cubo", new Vector3(0, 1, -4.5f), new Vector3(2, 2, 1), "piedra", null, default, true);
        P(i, "pilar_b", "cubo", new Vector3(0, 1, 4.5f), new Vector3(2, 2, 1), "piedra", null, default, true);
        // Con curva: un puente colgante recto tendría una tensión enorme.
        Vector3 Nudo(int k) { float z = -4 + k * .8f; return new Vector3(0, 1.95f - .6f * (1 - z * z / 16), z); }
        string prev = "pilar_a";
        for (int k = 0; k < 10; k++)
        {
            Vector3 a = Nudo(k), b = Nudo(k + 1);
            string id = "tabla" + k;
            P(i, id, "cubo", (a + b) / 2, new Vector3(1.6f, .1f, (b - a).magnitude - .06f), null, null, Quaternion.LookRotation(b - a).eulerAngles);
            Bis(i, prev, id, a);
            prev = id;
        }
        Bis(i, prev, "pilar_b", Nudo(10));
        P(i, "carga", "cubo", new Vector3(0, 2.2f, 0), Vector3.one * .8f, "madera", "rojo");
    }

    static void Bis(InventoDatos i, string a, string b, Vector3 punto)
    {
        var c = C(i, a, b, "bisagra");
        c.punto = punto.A(); c.eje = new[] { 1f, 0, 0 }; c.resistencia = 150000;
    }

    static void Domino(InventoDatos i)
    {
        for (int k = 0; k < 24; k++)
        {
            float a = k * .13f; var c = new Vector3(Mathf.Cos(a) * 5 - 5, 0, Mathf.Sin(a) * 5);
            float giro = -a * Mathf.Rad2Deg;
            var rot = new Vector3(k == 0 ? 18 : 0, giro, 0);
            P(i, "ficha" + k, "cubo", c + Vector3.up * (k == 0 ? .64f : .6f), new Vector3(.6f, 1.2f, .15f), "madera", k % 2 == 0 ? "cian" : "blanco", rot);
        }
    }

    static void Pendulo(InventoDatos i)
    {
        P(i, "soporte", "cubo", new Vector3(0, 4.5f, 0), Vector3.one * .3f, "metal", null, default, true);
        P(i, "barra1", "cubo", new Vector3(.75f, 4.5f, .3f), new Vector3(1.5f, .1f, .1f), "metal", "cian");
        P(i, "barra2", "cubo", new Vector3(2.25f, 4.5f, .5f), new Vector3(1.5f, .1f, .1f), "metal", "naranja");
        P(i, "bola", "esfera", new Vector3(3f, 4.5f, .5f), Vector3.one * .35f, "metal", "rojo");
        C(i, "barra2", "bola");
        var a = C(i, "soporte", "barra1", "bisagra"); a.punto = new[] { 0, 4.5f, .3f }; a.eje = new[] { 0f, 0, 1 };
        var b = C(i, "barra1", "barra2", "bisagra"); b.punto = new[] { 1.5f, 4.5f, .4f }; b.eje = new[] { 0f, 0, 1 };
    }

    static void Torre(InventoDatos i)
    {
        for (int k = 0; k < 10; k++)
            for (int s = -1; s <= 1; s += 2)
                P(i, $"bloque{k}_{(s < 0 ? 0 : 1)}", "cubo", new Vector3(k % 2 == 0 ? s * .5f : 0, .2f + k * .4f, k % 2 == 0 ? 0 : s * .5f),
                  k % 2 == 0 ? new Vector3(.45f, .4f, 1.5f) : new Vector3(1.5f, .4f, .45f), "madera", k % 2 == 0 ? "naranja" : "amarillo");
    }

    static void Piston(InventoDatos i)
    {
        P(i, "base", "cubo", new Vector3(0, .25f, 0), new Vector3(1.2f, .5f, 1.2f), "metal", null, default, true);
        P(i, "plataforma", "cubo", new Vector3(0, .8f, 0), new Vector3(1, .15f, 1), "metal", "amarillo");
        P(i, "caja", "cubo", new Vector3(0, 1.15f, 0), Vector3.one * .5f);
        var c = C(i, "base", "plataforma", "piston"); c.recorrido = 1; c.velocidad = 20; c.fuerza = 20000;
    }
}
