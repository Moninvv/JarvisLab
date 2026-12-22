using System.Linq;
using UnityEngine;

/// Ejemplos con máquinas, juegos y cosas que romper.
public static partial class Plantillas
{
    static bool Maquinas(InventoDatos i, string n)
    {
        switch (n)
        {
            case "grua": Grua(i); return true;
            case "ascensor": Ascensor(i); return true;
            case "noria": Noria(i); return true;
            case "carrusel": Carrusel(i); return true;
            case "molino": Molino(i); return true;
            case "fabrica": Fabrica(i); return true;
            case "engranajes": Engranajes(i); return true;
            case "castillo": Castillo(i); return true;
            case "demolicion": Demolicion(i); return true;
            case "dinamita": Dinamita(i); return true;
            case "bolos": Bolos(i); return true;
            case "canicas": Canicas(i); return true;
            case "trampolines": Trampolines(i); return true;
            case "balancin": Balancin(i); return true;
            case "columpio": Columpio(i); return true;
            case "casa": Casa(i); return true;
            default: return false;
        }
    }

    /// Pieza fija al mundo.
    static PiezaDatos A(InventoDatos i, string id, string tipo, Vector3 pos, Vector3 tam, string mat = null, string color = null, Vector3 rot = default) => P(i, id, tipo, pos, tam, mat, color, rot, true);

    static ConexionDatos Motor(InventoDatos i, string a, string b, Vector3 punto, Vector3 eje, float rpm, float fuerza, string control = "siempre")
    { var c = C(i, a, b, "motor"); c.punto = punto.A(); c.eje = eje.A(); c.velocidad = rpm; c.fuerza = fuerza; c.control = control; return c; }

    static void Grua(InventoDatos i)
    {
        A(i, "base", "cubo", V(0, .25f, 0), V(3, .5f, 3), "hormigon");
        A(i, "torre", "viga", V(0, 4.4f, 0), V(.7f, .7f, 7.8f), "plastico", "amarillo", V(90, 0, 0));   // de metal, el imán se pegaría a la propia grúa
        P(i, "brazo", "viga", V(0, 8.65f, 3), V(.45f, .6f, 10), "plastico", "amarillo").masa = 400;
        U(i, "brazo", "contrapeso", "cubo", V(0, 8.2f, -1.6f), V(1.1f, .9f, .8f), "hormigon", null, default, 1500);
        U(i, "brazo", "cabina", "cubo", V(.75f, 8.4f, .3f), V(.9f, 1, 1), "cristal", null, default, 40);
        U(i, "brazo", "polea", "cilindro", V(0, 8.25f, 7), V(.4f, .5f, .4f), "plastico", null, V(0, 0, 90), 20);
        P(i, "iman", "iman", V(0, 1.9f, 7), V(1.1f, .6f, 1), null, "rojo", V(180, 0, 0)).masa = 60;
        i.piezas[i.piezas.Count - 1].potencia = 4000; i.piezas[i.piezas.Count - 1].control = "espacio";
        C(i, "polea", "iman", "cuerda");
        Motor(i, "torre", "brazo", V(0, 8.3f, 0), Vector3.up, 4, 80000, "giro");
        int n = 0;
        foreach (var g in new[] { 0, -35, 40, 75 })
            P(i, "chatarra" + n++, "caja", Quaternion.Euler(0, g, 0) * V(0, .35f, 7), Vector3.one * .7f, "metal", n % 2 == 0 ? "azul" : "naranja", V(0, g, 0)).masa = 60;
    }

    static void Ascensor(InventoDatos i)
    {
        A(i, "base", "cubo", V(0, .1f, 0), V(2.8f, .2f, 2.8f), "hormigon");
        foreach (var x in new[] { -1.25f, 1.25f }) foreach (var z in new[] { -1.25f, 1.25f })
            A(i, "guia" + (x < 0 ? "i" : "d") + (z < 0 ? "t" : "f"), "viga", V(x, 3.9f, z), V(.18f, .18f, 7.4f), null, "gris", V(90, 0, 0));
        A(i, "techo", "tabla", V(0, 7.65f, 0), V(2.8f, .1f, 2.8f), "metal", "gris");
        A(i, "piso2", "cubo", V(0, 5.2f, -2.4f), V(2.8f, .2f, 2), "hormigon");
        P(i, "plataforma", "cubo", V(0, .35f, 0), V(2, .15f, 2), "metal", "amarillo").masa = 200;
        var c = C(i, "base", "plataforma", "piston"); c.recorrido = 4.9f; c.velocidad = 10; c.fuerza = 25000; c.control = "espacio";
        P(i, "pasajero", "muneco", V(-.4f, 1.33f, 0), V(.6f, 1.8f, .35f), null, "rojo");
        P(i, "maleta", "caja", V(.5f, .68f, .1f), Vector3.one * .5f).masa = 15;
    }

    static void Noria(InventoDatos i)
    {
        const float R = 3.2f; var c = V(0, 4.8f, 0);
        P(i, "eje", "cilindro", c, V(.5f, 1.8f, .5f), "metal", "dorado", V(90, 0, 0)).masa = 80;
        foreach (var z in new[] { -1, 1 })
        {
            string l = z < 0 ? "t" : "f";
            U(i, "eje", "aro_" + l, "anillo", c + V(0, 0, z * .75f), V(R * 2 + .5f, .16f, R * 2 + .5f), "metal", "rojo", V(90, 0, 0), 60);
            for (int k = 0; k < 4; k++) U(i, "eje", "radio_" + l + k, "cubo", c + V(0, 0, z * .75f), V(.1f, R * 2, .08f), "metal", "blanco", V(0, 0, k * 45), 10);
            foreach (var s in new[] { -1, 1 }) A(i, "pata_" + l + (s < 0 ? "i" : "d"), "viga", V(s * 1.05f, 2.4f, z * 1.25f), V(.2f, .2f, 5.24f), null, "azul", (Quaternion.Euler(0, 0, s * 23.6f) * Quaternion.Euler(90, 0, 0)).eulerAngles);
        }
        A(i, "soporte", "cilindro", c + V(0, 0, 1.25f), V(.35f, .5f, .35f), "metal", "azul", V(90, 0, 0));
        A(i, "soporte2", "cilindro", c + V(0, 0, -1.25f), V(.35f, .5f, .35f), "metal", "azul", V(90, 0, 0));
        Motor(i, "soporte", "eje", c, Vector3.forward, 4, 40000);
        var colores = new[] { "amarillo", "cian", "naranja", "verde", "rosa", "morado", "blanco", "rojo" };
        for (int k = 0; k < 8; k++)
        {
            var q = c + Quaternion.Euler(0, 0, 45 * k + 22.5f) * V(0, R, 0);
            P(i, "cabina" + k, "cubo", q - V(0, 1, 0), V(.95f, .4f, .95f), "plastico", colores[k]).masa = 15;
            U(i, "cabina" + k, "barra" + k, "cilindro", q - V(0, .45f, 0), V(.07f, 1, .07f), "metal", null, default, 2);
            U(i, "cabina" + k, "toldo" + k, "piramide", q - V(0, .08f, 0), V(1, .3f, 1), "plastico", colores[k], default, 2);
            var b = C(i, "eje", "cabina" + k, "bisagra"); b.punto = q.A(); b.eje = new[] { 0f, 0, 1 };
        }
    }

    static void Carrusel(InventoDatos i)
    {
        A(i, "base", "cilindro", V(0, .1f, 0), V(5.4f, .2f, 5.4f), "hormigon");
        P(i, "plataforma", "cilindro", V(0, .35f, 0), V(5, .15f, 5), "madera", "rosa").masa = 300;
        U(i, "plataforma", "poste", "columna", V(0, 1.95f, 0), V(.7f, 3.05f, .7f), "madera", "blanco", default, 60);
        U(i, "plataforma", "techo", "cono", V(0, 4, 0), V(5.4f, 1.1f, 5.4f), "plastico", "rojo", default, 60);
        U(i, "plataforma", "borde", "anillo", V(0, 3.5f, 0), V(5.5f, .25f, 5.5f), "metal", "dorado", default, 20);
        U(i, "plataforma", "punta", "estrella", V(0, 4.75f, 0), V(.6f, .6f, .12f), null, null, default, 2);
        Motor(i, "base", "plataforma", V(0, .35f, 0), Vector3.up, 8, 8000);
        var colores = new[] { "cian", "amarillo", "verde", "naranja", "morado", "azul" };
        for (int k = 0; k < 6; k++)
        {
            var q = Quaternion.Euler(0, 60 * k, 0); var r = V(0, 60 * k + 90, 0);
            U(i, "plataforma", "barra" + k, "cilindro", q * V(0, 1.95f, 1.8f), V(.07f, 3.05f, .07f), "metal", "dorado", default, 4);
            U(i, "plataforma", "asiento" + k, "asiento", q * V(0, 1.15f, 1.8f), V(.6f, .8f, .7f), null, colores[k], r, 10);
            U(i, "plataforma", "luz" + k, "luz", q * V(0, 3.3f, 2.55f), Vector3.one * .16f, null, "amarillo", default, 1).potencia = 1;
        }
        P(i, "nino", "muneco", Quaternion.Euler(0, 30, 0) * V(0, .43f + .6f, 1.8f), V(.4f, 1.2f, .25f), null, "azul", V(0, 120, 0)).masa = 30;
    }

    static void Molino(InventoDatos i)
    {
        A(i, "torre", "hexagono", V(0, 2.5f, 0), V(3, 5, 3), "piedra", "blanco");
        A(i, "techo", "cono", V(0, 5.75f, 0), V(3.6f, 1.5f, 3.6f), "madera", "marron");
        A(i, "puerta", "puerta", V(0, 1.05f, 1.33f), V(1, 2.1f, .12f));
        A(i, "ventana", "ventana", V(0, 3.1f, 1.33f), V(.8f, .8f, .12f));
        A(i, "eje", "cilindro", V(0, 4.5f, 1.5f), V(.35f, .8f, .35f), "madera", "marron", V(90, 0, 0));
        P(i, "aspas", "cilindro", V(0, 4.5f, 2.05f), V(.6f, .25f, .6f), "madera", "marron", V(90, 0, 0)).masa = 40;
        for (int k = 0; k < 4; k++)
        {
            var q = Quaternion.Euler(0, 0, 90 * k);
            U(i, "aspas", "palo" + k, "cubo", V(0, 4.5f, 2.1f) + q * V(0, 1.55f, 0), V(.12f, 3, .08f), "madera", "marron", V(0, 0, 90 * k), 6);
            U(i, "aspas", "vela" + k, "cubo", V(0, 4.5f, 2.05f) + q * V(.36f, 1.9f, 0), V(.6f, 2.2f, .04f), "espuma", "#F1E9D6", V(0, 0, 90 * k), 3);
        }
        Motor(i, "eje", "aspas", V(0, 4.5f, 2.05f), Vector3.forward, 10, 5000);
        A(i, "arbol", "arbol", V(-4, 2, -1), V(2.2f, 4, 2.2f));
        A(i, "arbol2", "arbol", V(3.8f, 1.5f, -2), V(1.7f, 3, 1.7f));
        foreach (var s in new[] { -1, 1 }) A(i, "valla" + s, "valla", V(s * 2.2f, .45f, 2.8f), V(2.2f, .9f, .12f));
    }

    static void Fabrica(InventoDatos i)
    {
        // Cuatro cintas en cuadro: cada una entrega en el principio de la siguiente.
        foreach (var (id, x, z, g) in new[] { ("cinta_a", -2f, -.6f, 0f), ("cinta_b", -.6f, 2f, 90f), ("cinta_c", 2f, .6f, 180f), ("cinta_d", .6f, -2f, 270f) })
            A(i, id, "cinta", V(x, .4f, z), V(1.2f, .8f, 4), null, "naranja", V(0, g, 0)).potencia = 1.6f;
        foreach (var (id, x, z, g) in new[] { ("arco_a", -2f, 0f, 0f), ("arco_c", 2f, 0f, 0f) })
        {
            A(i, id, "arco", V(x, 1.25f, z), V(1.8f, 2.5f, .7f), "metal", "azul", V(0, g, 0));
            A(i, "luz_" + id, "luz", V(x, 2.65f, z), Vector3.one * .3f, null, "rojo").potencia = 3;
        }
        A(i, "mando", "caja", V(0, .5f, 0), V(1, 1, .7f), "metal", "gris");
        A(i, "obrero", "muneco", V(0, .9f, -.75f), V(.6f, 1.8f, .35f), null, "amarillo");
        P(i, "caja1", "caja", V(-2, 1.11f, -1.6f), Vector3.one * .6f).masa = 15;
        P(i, "caja2", "caja", V(-2, 1.06f, .6f), Vector3.one * .5f, null, "azul").masa = 10;
        P(i, "barril1", "barril", V(.4f, 1.16f, 2), V(.5f, .7f, .5f)).masa = 20;
        P(i, "caja3", "caja", V(2, 1.11f, .8f), Vector3.one * .6f, null, "verde").masa = 15;
        P(i, "cono1", "trafico", V(.6f, 1.12f, -2), V(.45f, .62f, .45f));
    }

    static void Engranajes(InventoDatos i)
    {
        A(i, "panel", "cubo", V(0, 1.5f, -.3f), V(5, 3, .15f), "madera", "#3A4048");
        const float d = 1.4f;
        for (int k = 0; k < 3; k++)
        {
            var c = V((k - 1) * d * .905f, 1.6f, 0);
            // El del medio, girado medio diente para que encaje.
            P(i, "rueda" + k, "engranaje", c, V(d, .22f, d), null, k == 0 ? "naranja" : k == 1 ? "dorado" : "cian", (Quaternion.Euler(0, 0, k == 1 ? 15 : 0) * Quaternion.Euler(90, 0, 0)).eulerAngles).masa = 10;
            if (k == 0) Motor(i, "panel", "rueda0", c, Vector3.forward, 12, 600);
            else { var b = C(i, "panel", "rueda" + k, "bisagra"); b.punto = c.A(); b.eje = new[] { 0f, 0, 1 }; }
        }
        U(i, "rueda2", "flecha", "estrella", V(d * .905f, 1.6f, .2f), V(.5f, .5f, .1f), null, null, default, 1);
    }

    static void Castillo(InventoDatos i)
    {
        // Bloques sueltos: todo se puede derribar.
        foreach (var x in new[] { -2.6f, 2.6f }) foreach (var z in new[] { 12f, 16f })
        {
            string l = (x < 0 ? "i" : "d") + (z < 13 ? "f" : "t");
            for (int k = 0; k < 3; k++) P(i, "torre_" + l + k, "hexagono", V(x, .6f + k * 1.2f, z), V(1.5f, 1.2f, 1.5f), "piedra", k % 2 == 0 ? "#8F8A80" : "#A39D92").masa = 250;
            P(i, "tejado_" + l, "cono", V(x, 4.2f, z), V(1.7f, 1.2f, 1.7f), "madera", "rojo").masa = 40;
        }
        for (int f = 0; f < 3; f++)
            for (int k = 0; k < 4; k++)
                P(i, $"muro{f}_{k}", "cubo", V((k - 1.5f) * .9f, .4f + f * .8f, 12), V(.88f, .8f, .5f), "piedra", (f + k) % 2 == 0 ? "#8F8A80" : "#A39D92").masa = 120;
        for (int k = 0; k < 2; k++) P(i, "almena" + k, "cubo", V((k - .5f) * 1.8f, 2.65f, 12), V(.6f, .5f, .5f), "piedra", "#8F8A80").masa = 50;
        P(i, "rey", "muneco", V(0, .9f, 14.5f), V(.6f, 1.8f, .35f), null, "morado", V(0, 180, 0));
        var c = A(i, "canon", "canon", V(0, .95f, .3f), V(.7f, 2.4f, .7f), null, null, V(86, 0, 0)); c.potencia = 32;
        foreach (var s in new[] { -1, 1 }) A(i, "rueda" + s, "rueda", V(s * .5f, .5f, -.2f), V(1, .15f, 1), "madera", "marron", V(0, 0, 90));
        A(i, "bandera", "bandera", V(1.6f, 1.25f, 0), V(1.2f, 2.5f, .06f));
    }

    static void Demolicion(InventoDatos i)
    {
        A(i, "poste", "viga", V(0, 4.5f, -6), V(.6f, .6f, 9), null, "amarillo", V(90, 0, 0));
        A(i, "base", "cubo", V(0, .25f, -6), V(2.4f, .5f, 2.4f), "hormigon");
        A(i, "brazo", "viga", V(0, 9.25f, -2.5f), V(.45f, .5f, 8), null, "amarillo");
        A(i, "gancho", "cubo", V(0, 8.9f, 1), Vector3.one * .2f, "metal");
        // Empieza apartada: al simular se balancea y golpea el muro.
        var bola = V(0, 8.9f, 1) + Quaternion.Euler(62, 0, 0) * V(0, -7.4f, 0);
        P(i, "bola", "esfera", bola, Vector3.one * 1.3f, "metal", "#3A4048").masa = 1800;
        C(i, "gancho", "bola", "cuerda");
        for (int f = 0; f < 6; f++)
            for (int k = 0; k < 5; k++)
            {
                bool par = f % 2 == 0; if (!par && k == 4) continue;
                P(i, $"ladrillo{f}_{k}", "cubo", V((k - (par ? 2 : 1.5f)) * 1.01f, .25f + f * .5f, 2.2f), V(1, .5f, .5f), "ladrillo", null).masa = 60;
            }
    }

    static void Dinamita(InventoDatos i)
    {
        P(i, "tnt", "explosivo", V(0, .3f, 0), V(.45f, .6f, .45f));
        for (int k = 0; k < 6; k++) P(i, "barril" + k, "barril", Quaternion.Euler(0, 60 * k, 0) * V(0, .5f, .85f), V(.7f, 1, .7f), null, k % 2 == 0 ? "rojo" : "azul").masa = 40;
        P(i, "tapa", "tabla", V(0, 1.06f, 0), V(2.2f, .1f, 2.2f)).masa = 30;
        for (int k = 0; k < 4; k++) P(i, "caja" + k, "caja", V(k % 2 == 0 ? -.45f : .45f, 1.52f, k < 2 ? -.45f : .45f), Vector3.one * .8f).masa = 20;
        P(i, "tnt2", "explosivo", V(0, 2.23f, 0), V(.45f, .6f, .45f));
        P(i, "caja4", "caja", V(-.45f, 2.23f, .5f), Vector3.one * .6f, null, "naranja").masa = 10;
        P(i, "aviso", "trafico", V(2.4f, .35f, 1.5f), V(.5f, .7f, .5f));
        P(i, "aviso2", "trafico", V(-2.4f, .35f, 1.5f), V(.5f, .7f, .5f));
    }

    static void Bolos(InventoDatos i)
    {
        A(i, "pista", "tabla", V(0, .05f, 0), V(1.8f, .1f, 15), "madera");
        foreach (var s in new[] { -1, 1 }) A(i, "borde" + s, "cubo", V(s * 1, .15f, 0), V(.15f, .3f, 15), "madera", "marron");
        A(i, "fondo", "muro", V(0, .75f, 7.7f), V(2.6f, 1.5f, .3f));
        A(i, "rampa", "rampa", V(0, 1, -5.8f), V(1.7f, 1.8f, 3.4f), "madera", "rojo", V(0, 180, 0));
        P(i, "bola", "esfera", V(0, 2.02f, -7.1f), Vector3.one * .5f, "piedra", "azul").masa = 30;
        int n = 0;
        for (int f = 0; f < 4; f++) for (int k = 0; k <= f; k++)
            P(i, "bolo" + n++, "barril", V((k - f / 2f) * .42f, .38f, 5 + f * .38f), V(.2f, .56f, .2f), "plastico", n % 2 == 0 ? "blanco" : "#F4F6F8").masa = 1.5f;
    }

    static void Canicas(InventoDatos i)
    {
        for (int k = 0; k < 4; k++)
        {
            int s = k % 2 == 0 ? 1 : -1;      // hacia dónde baja
            A(i, "carril" + k, "cubo", V(-s * .66f, 5.2f - k * 1.35f, 0), V(4, .1f, .7f), "madera", k % 2 == 0 ? "naranja" : "cian", V(0, 0, -s * 14));
        }
        foreach (var s in new[] { -1, 1 })
        {
            A(i, "poste" + s, "cubo", V(s * 2.7f, 3.2f, 0), V(.12f, 6.4f, .8f), "madera", "marron");
            A(i, "vidrio" + s, "cubo", V(0, 3.2f, s * .4f), V(5.3f, 6.4f, .04f), "cristal");
        }
        var colores = new[] { "rojo", "azul", "amarillo", "verde", "morado", "blanco" };
        for (int k = 0; k < 6; k++) P(i, "canica" + k, "esfera", V(-2.2f + k * .36f, 5.8f - k * .0898f, k % 2 == 0 ? .1f : -.1f), Vector3.one * .3f, "cristal", colores[k]);
        foreach (var p in i.piezas) if (p.id.StartsWith("canica")) p.material = "metal";
    }

    static void Trampolines(InventoDatos i)
    {
        int n = 0;
        foreach (var (x, v, color) in new[] { (-3.5f, 7f, "azul"), (0f, 9f, "rojo"), (3.5f, 11f, "verde") })
            A(i, "trampolin" + n++, "trampolin", V(x, .25f, 0), V(2.6f, .5f, 2.6f), null, color).potencia = v;
        P(i, "pelota", "esfera", V(-3.5f, 3, 0), Vector3.one * .8f, "rebote", "amarillo").masa = 5;
        P(i, "acrobata", "muneco", V(0, 3, 0), V(.6f, 1.8f, .35f), null, "naranja");
        P(i, "caja", "caja", V(3.5f, 3, 0), Vector3.one * .9f).masa = 20;
    }

    static void Balancin(InventoDatos i)
    {
        A(i, "soporte", "prisma", V(0, .5f, 0), V(1, 1, 1.2f), "metal", "azul");
        // Ya inclinado: si cayera al empezar, el valiente saldría rodando antes de tiempo.
        var eje = V(0, 1.08f, 0); var q = Quaternion.Euler(0, 0, 12); var r = V(0, 0, 12);
        P(i, "tabla", "tabla", eje, V(5.4f, .12f, .9f), "madera", "amarillo", r).masa = 40;
        U(i, "tabla", "tope", "cubo", eje + q * V(-2.66f, .12f, 0), V(.08f, .14f, .9f), "madera", "marron", r, 1);
        var b = C(i, "soporte", "tabla", "bisagra"); b.punto = eje.A(); b.eje = new[] { 0f, 0, 1 }; b.min = -24; b.max = 0;
        P(i, "valiente", "muneco", eje + q * V(-2.28f, .97f, 0), V(.6f, 1.8f, .35f), null, "rojo", r).masa = 35;
        P(i, "piedra", "esfera", V(2.3f, 10, 0), Vector3.one * .9f, "piedra").masa = 700;
        A(i, "diana", "diana", V(0, 6, -2.5f), V(1.6f, 1.6f, .15f));
        A(i, "palo", "cilindro", V(0, 2.6f, -2.6f), V(.12f, 5.2f, .12f), "metal");
    }

    static void Columpio(InventoDatos i)
    {
        foreach (var x in new[] { -1.6f, 1.6f }) foreach (var s in new[] { -1, 1 })
            A(i, "pata" + (x < 0 ? "i" : "d") + s, "cilindro", V(x, 1.75f, s * .6f), V(.12f, 3.7f, .12f), "metal", "azul", V(s * -18.9f, 0, 0));
        A(i, "barra", "cilindro", V(0, 3.5f, 0), V(.12f, 3.4f, .12f), "metal", "azul", V(0, 0, 90));
        // Rígido, colgado de una bisagra, y apartado del centro para que empiece a mecerse solo.
        var q = Quaternion.Euler(35, 0, 0); var eje = V(0, 3.5f, 0); var r = V(35, 0, 0);
        P(i, "asiento", "tabla", eje + q * V(0, -2.8f, 0), V(1, .08f, .45f), "madera", "rojo", r).masa = 8;
        U(i, "asiento", "nina", "muneco", eje + q * V(0, -2.1f, 0), V(.45f, 1.3f, .28f), null, "rosa", r, 30);
        foreach (var x in new[] { -.45f, .45f }) U(i, "asiento", x < 0 ? "tirante_i" : "tirante_d", "cilindro", eje + q * V(x, -1.4f, 0), V(.05f, 2.8f, .05f), "metal", null, r, 1);
        var b = C(i, "barra", "asiento", "bisagra"); b.punto = eje.A(); b.eje = new[] { 1f, 0, 0 };
    }

    static void Casa(InventoDatos i)
    {
        A(i, "suelo", "cubo", V(0, .05f, 0), V(5.4f, .1f, 4.4f), "madera", "marron");
        A(i, "pared_t", "muro", V(0, 1.4f, -2), V(5, 2.6f, .2f));
        foreach (var s in new[] { -1, 1 })
        {
            A(i, "pared_" + (s < 0 ? "i" : "d"), "muro", V(s * 2.4f, 1.4f, 0), V(3.8f, 2.6f, .2f), null, null, V(0, 90, 0));
            A(i, "frente_" + (s < 0 ? "i" : "d"), "muro", V(s * 1.53f, 1.4f, 2), V(1.94f, 2.6f, .2f));
            A(i, "ventana_" + (s < 0 ? "i" : "d"), "ventana", V(s * 1.6f, 1.6f, 2), V(1, 1, .3f));
        }
        A(i, "dintel", "cubo", V(0, 2.5f, 2), V(1.12f, .4f, .2f), "madera", "blanco");
        A(i, "tejado", "prisma", V(0, 3.4f, 0), V(6, 1.4f, 5), "madera", "rojo");
        A(i, "chimenea", "cubo", V(1.4f, 3.9f, -1), V(.5f, 1.4f, .5f), "ladrillo");
        P(i, "puerta", "puerta", V(0, 1.2f, 2), V(1.02f, 2.1f, .1f)).masa = 20;
        var b = C(i, "frente_i", "puerta", "bisagra"); b.punto = new[] { -.51f, 1.2f, 2 }; b.eje = new[] { 0f, 1, 0 }; b.min = -110; b.max = .5f;
        P(i, "mesa", "mesa", V(.9f, .5f, -.8f), V(1.4f, .8f, .8f));
        P(i, "silla", "silla", V(.9f, .6f, .1f), V(.5f, 1, .5f), null, null, V(0, 180, 0));
        P(i, "dueno", "muneco", V(-1.8f, .9f, 3.6f), V(.6f, 1.8f, .35f), null, "verde");
        A(i, "arbol", "arbol", V(-4.2f, 2, 1.5f), V(2.2f, 4, 2.2f));
        foreach (var x in new[] { -2.4f, 2.4f }) A(i, "valla" + (x < 0 ? "i" : "d"), "valla", V(x, .45f, 4.6f), V(2.4f, .9f, .12f));
        A(i, "farol", "neon", V(.75f, 2.3f, 2.2f), V(.08f, .4f, .08f), null, "amarillo");
    }
}
