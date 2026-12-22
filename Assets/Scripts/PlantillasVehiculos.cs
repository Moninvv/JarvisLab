using UnityEngine;

/// Ejemplos que se conducen o vuelan. El frente es +Z.
public static partial class Plantillas
{
    static readonly Vector3 Tumbado = new Vector3(90, 0, 0);      // eje Y local hacia +Z

    static bool Vehiculos(InventoDatos i, string n)
    {
        switch (n)
        {
            case "camion": Camion(i); return true;
            case "monster": Monster(i); return true;
            case "carreras": Carreras(i); return true;
            case "buggy": Buggy(i); return true;
            case "tanque": Tanque(i); return true;
            case "montacargas": Montacargas(i); return true;
            case "robot": Robot(i); return true;
            case "salto": Salto(i); return true;
            case "avioneta": Avioneta(i); return true;
            case "nave": Nave(i); return true;
            case "helicoptero": Helicoptero(i); return true;
            case "ovni": Ovni(i); return true;
            case "aerodeslizador": Aerodeslizador(i); return true;
            case "aerostatico": Aerostatico(i); return true;
            default: return false;
        }
    }

    static void Camion(InventoDatos i)
    {
        P(i, "chasis", "cubo", V(0, .85f, 0), V(1.4f, .3f, 6), "metal", "#3A4048").masa = 1500;
        U(i, "chasis", "cabina", "cubo", V(0, 1.7f, 2.1f), V(2, 1.4f, 1.5f), "plastico", "azul", default, 300);
        U(i, "chasis", "visera", "prisma", V(0, 2.6f, 2.1f), V(1.9f, .4f, 1.4f), "plastico", "azul", default, 30);
        U(i, "chasis", "parabrisas", "cubo", V(0, 1.95f, 2.88f), V(1.7f, .65f, .06f), "cristal", null, default, 15);
        U(i, "chasis", "remolque", "cubo", V(0, 2.05f, -.95f), V(2.1f, 2.1f, 4), "plastico", "blanco", default, 500);
        foreach (var s in new[] { -1, 1 })
        {
            U(i, "chasis", "franja" + s, "cubo", V(s * 1.06f, 1.9f, -.95f), V(.03f, .4f, 3.9f), "plastico", "naranja", default, 5);
            U(i, "chasis", "escape" + s, "cilindro", V(s * .85f, 2.3f, 1.2f), V(.13f, 2.2f, .13f), "metal", null, default, 10);
        }
        U(i, "chasis", "parachoques", "cubo", V(0, .75f, 3.05f), V(2, .35f, .2f), "metal", null, default, 40);
        Faros(i, "chasis", .75f, 1.15f, 2.9f);
        Rodar(i, "chasis", .95f, .95f, .35f, new[] { 2.05f }, new[] { -1.1f, -2.2f }, 250, "rueda", 40);
    }

    static void Monster(InventoDatos i)
    {
        P(i, "chasis", "cubo", V(0, 1.55f, 0), V(1.2f, .3f, 3.4f), "metal", "#3A4048").masa = 1000;
        U(i, "chasis", "carroceria", "cubo", V(0, 2, 0), V(1.9f, .6f, 4), "plastico", "morado", default, 150);
        U(i, "chasis", "techo", "cabina", V(0, 2.65f, -.3f), V(1.6f, .8f, 2.1f));
        U(i, "chasis", "toma", "cubo", V(0, 2.4f, 1.3f), V(.6f, .25f, .7f), "metal", "dorado", default, 15);
        foreach (var s in new[] { -1, 1 })
        {
            U(i, "chasis", "neon" + s, "neon", V(s * .97f, 1.75f, 0), V(.08f, 3.6f, .08f), null, "verde", Tumbado);
            U(i, "chasis", "escape" + s, "cilindro", V(s * .75f, 2.75f, -1.6f), V(.14f, 1.1f, .14f), "metal", null, V(-20, 0, 0), 8);
        }
        U(i, "chasis", "bandera", "bandera", V(.5f, 3.4f, -1.85f), V(.9f, 2.1f, .06f), null, "rojo");
        Faros(i, "chasis", .65f, 2.05f, 2.05f, .25f);
        Rodar(i, "chasis", 1.5f, 1.7f, .8f, new[] { 1.45f }, new[] { -1.45f }, 220, "todoterreno", 110);
    }

    static void Carreras(InventoDatos i)
    {
        P(i, "chasis", "cubo", V(0, .34f, 0), V(.9f, .24f, 3.4f), "carbono").masa = 500;
        U(i, "chasis", "morro", "cono", V(0, .36f, 2.35f), V(.85f, 1.3f, .26f), "plastico", "rojo", Tumbado, 20);
        U(i, "chasis", "capo", "cubo", V(0, .5f, .95f), V(.7f, .16f, 1.5f), "plastico", "rojo", default, 20);
        U(i, "chasis", "motor", "capsula", V(0, .62f, -.95f), V(.6f, 1.7f, .6f), "plastico", "rojo", Tumbado, 40);
        U(i, "chasis", "casco", "esfera", V(0, .78f, .05f), Vector3.one * .34f, "plastico", "amarillo", default, 5);
        U(i, "chasis", "volante", "volante", V(0, .68f, .42f), V(.34f, .05f, .34f), null, null, V(-60, 0, 0));
        foreach (var s in new[] { -1, 1 })
        {
            U(i, "chasis", "ponton" + s, "cubo", V(s * .62f, .4f, -.2f), V(.45f, .32f, 1.2f), "plastico", "rojo", default, 25);
            U(i, "chasis", "soporte" + s, "cubo", V(s * .4f, .78f, -1.75f), V(.05f, .6f, .25f), "carbono", null, default, 4);
            U(i, "chasis", "placa" + s, "cubo", V(s * .84f, .24f, 2.75f), V(.04f, .2f, .5f), "plastico", "blanco", default, 2);
        }
        U(i, "chasis", "aleron", "cubo", V(0, 1.1f, -1.8f), V(1.5f, .05f, .45f), "carbono", "blanco", default, 8);
        U(i, "chasis", "aleron_f", "cubo", V(0, .18f, 2.75f), V(1.7f, .05f, .45f), "carbono", "blanco", default, 8);
        Rodar(i, "chasis", 1.02f, .72f, .36f, new[] { 1.4f }, new[] { -1.4f }, 700, "rueda", 20);
    }

    static void Buggy(InventoDatos i)
    {
        P(i, "chasis", "cubo", V(0, .62f, 0), V(1.1f, .12f, 2.8f), "metal", "#3A4048").masa = 450;
        U(i, "chasis", "morro", "prisma", V(0, .85f, 1.15f), V(1, .35f, .7f), "plastico", "verde", default, 15);
        U(i, "chasis", "motor", "cubo", V(0, .9f, -1.1f), V(.7f, .45f, .55f), "metal", null, default, 60);
        foreach (var s in new[] { -1, 1 })
        {
            U(i, "chasis", "asiento" + s, "asiento", V(s * .28f, 1.05f, -.3f), V(.48f, .75f, .5f));
            U(i, "chasis", "barra_f" + s, "cilindro", V(s * .52f, 1.2f, .55f), V(.07f, 1.15f, .07f), "metal", "verde", V(-20, 0, 0), 6);
            U(i, "chasis", "barra_t" + s, "cilindro", V(s * .52f, 1.2f, -.75f), V(.07f, 1.1f, .07f), "metal", "verde", default, 6);
            U(i, "chasis", "barra_s" + s, "cilindro", V(s * .52f, 1.74f, -.2f), V(.07f, 1.2f, .07f), "metal", "verde", Tumbado, 6);
        }
        U(i, "chasis", "volante", "volante", V(-.28f, 1.12f, .3f), V(.36f, .06f, .36f), null, null, V(-60, 0, 0));
        U(i, "chasis", "neon", "neon", V(0, 1.8f, .4f), V(.08f, .9f, .08f), null, "blanco", V(0, 0, 90));
        Faros(i, "chasis", .35f, .8f, 1.55f);
        Rodar(i, "chasis", .88f, .9f, .4f, new[] { 1.05f }, new[] { -1.05f }, 350, "todoterreno", 25);
    }

    static void Tanque(InventoDatos i)
    {
        const string verde = "#5E6B3E", claro = "#73824C";
        P(i, "casco", "cubo", V(0, .95f, 0), V(1.9f, .6f, 4.2f), "metal", verde).masa = 3000;
        U(i, "casco", "frente", "cubo", V(0, .95f, 2.2f), V(1.9f, .42f, .42f), "metal", claro, V(45, 0, 0), 100);
        U(i, "casco", "torre", "hexagono", V(0, 1.5f, -.3f), V(1.8f, .5f, 1.8f), "metal", claro, default, 500);
        U(i, "casco", "escotilla", "cupula", V(-.3f, 1.85f, -.5f), V(.6f, .2f, .6f), "metal", verde, default, 20);
        var c = U(i, "casco", "canon", "canon", V(0, 1.62f, 1.45f), V(.42f, 2.6f, .42f), null, null, V(84, 0, 0), 150); c.potencia = 45;
        foreach (var s in new[] { -1, 1 })
            U(i, "casco", "guardabarros" + s, "cubo", V(s * 1.27f, 1, 0), V(.62f, .08f, 4.4f), "metal", verde, default, 40);
        U(i, "casco", "bandera", "bandera", V(.75f, 2.4f, -1.2f), V(.7f, 1.4f, .05f), null, "amarillo", default, 3);
        Faros(i, "casco", .7f, 1.3f, 2.15f);
        Rodar(i, "casco", 1.28f, .85f, .5f, new[] { 1.6f }, new[] { .53f, -.53f, -1.6f }, 200, "todoterreno", 60);
    }

    static void Montacargas(InventoDatos i)
    {
        P(i, "chasis", "cubo", V(0, .62f, -.35f), V(1, .6f, 1.9f), "metal", "amarillo").masa = 1500;
        U(i, "chasis", "contrapeso", "cubo", V(0, .85f, -1.45f), V(1.05f, .9f, .45f), "metal", "#3A4048", default, 500);
        U(i, "chasis", "asiento", "asiento", V(0, 1.27f, -.75f), V(.55f, .7f, .55f));
        U(i, "chasis", "volante", "volante", V(0, 1.3f, .05f), V(.4f, .06f, .4f), null, null, V(-50, 0, 0));
        foreach (var s in new[] { -1, 1 })
        {
            U(i, "chasis", "mastil" + s, "viga", V(s * .33f, 1.45f, .78f), V(.14f, .16f, 2.6f), null, "#3A4048", Tumbado, 40);
            U(i, "chasis", "barra_f" + s, "cilindro", V(s * .46f, 1.5f, .45f), V(.06f, 1.25f, .06f), "metal", "negro", default, 5);
            U(i, "chasis", "barra_t" + s, "cilindro", V(s * .46f, 1.65f, -1.2f), V(.06f, 1, .06f), "metal", "negro", default, 5);
        }
        U(i, "chasis", "techo", "tabla", V(0, 2.15f, -.38f), V(1.05f, .06f, 1.8f), "metal", "amarillo", default, 20);
        P(i, "horquilla", "cubo", V(0, .42f, .98f), V(.95f, .6f, .07f), "metal", "#3A4048").masa = 40;
        foreach (var s in new[] { -1, 1 }) U(i, "horquilla", "una" + s, "cubo", V(s * .27f, .12f, 1.55f), V(.15f, .06f, 1.1f), "metal", "#3A4048", default, 15);
        var p = C(i, "chasis", "horquilla", "piston"); p.recorrido = 1.8f; p.velocidad = 18; p.fuerza = 15000; p.control = "espacio";
        P(i, "carga", "caja", V(0, .57f, 1.6f), V(.8f, .8f, .8f)).masa = 60;
        Faros(i, "chasis", .38f, 1.95f, .55f, .14f);
        Rodar(i, "chasis", .68f, .6f, .26f, new[] { .35f }, new[] { -1.15f }, 250, "rueda", 20);
    }

    static void Robot(InventoDatos i)
    {
        P(i, "base", "cubo", V(0, .5f, 0), V(.9f, .3f, 1.3f), "metal", "#3A4048").masa = 200;
        U(i, "base", "torso", "cubo", V(0, 1.15f, 0), V(.9f, .95f, .6f), "metal", "#C9D3DC", default, 60);
        U(i, "base", "pecho", "hexagono", V(0, 1.25f, .31f), V(.4f, .06f, .4f), "plastico", "cian", Tumbado, 2);
        U(i, "base", "cuello", "cilindro", V(0, 1.7f, 0), V(.2f, .2f, .2f), "metal", "#3A4048", default, 3);
        U(i, "base", "cabeza", "cubo", V(0, 2.02f, 0), V(.7f, .5f, .55f), "metal", "#C9D3DC", default, 15);
        U(i, "base", "boca", "neon", V(0, 1.88f, .29f), V(.05f, .4f, .05f), null, "cian", V(0, 0, 90), 1);
        U(i, "base", "antena", "cilindro", V(0, 2.42f, 0), V(.04f, .35f, .04f), "metal", null, default, 1);
        U(i, "base", "bola", "esfera", V(0, 2.62f, 0), Vector3.one * .12f, "plastico", "rojo", default, 1);
        foreach (var s in new[] { -1, 1 })
        {
            string l = s < 0 ? "_i" : "_d";
            U(i, "base", "ojo" + l, "luz", V(s * .17f, 2.1f, .29f), Vector3.one * .14f, null, "cian").potencia = 1.5f;
            P(i, "brazo" + l, "capsula", V(s * .6f, 1.2f, 0), V(.2f, .8f, .2f), "metal", "naranja").masa = 2;
            U(i, "brazo" + l, "mano" + l, "esfera", V(s * .6f, .76f, 0), Vector3.one * .26f, "metal", "#3A4048", default, 1);
            var m = C(i, "base", "brazo" + l, "motor"); m.punto = new[] { s * .6f, 1.5f, 0 }; m.eje = new[] { 1f, 0, 0 }; m.velocidad = 20 * s; m.fuerza = 100; m.control = "oscila";
        }
        Rodar(i, "base", .6f, .5f, .2f, new[] { .42f }, new[] { -.42f }, 350, "rueda", 10);
    }

    static void Salto(InventoDatos i)
    {
        Coche(i);
        P(i, "rampa", "rampa", V(0, .9f, 16), V(4.5f, 1.8f, 6), "madera", "naranja", default, true);
        P(i, "aro", "anillo", V(0, 4, 25), V(7, .7f, 7), "metal", "rojo", Tumbado, true);
        foreach (var s in new[] { -1, 1 })
        {
            P(i, "poste" + s, "cilindro", V(s * 3.7f, 2, 25), V(.2f, 4, .2f), "metal", null, default, true);
            P(i, "neon" + s, "neon", V(s * 2.3f, 1.05f, 16), V(.1f, 6.2f, .1f), null, "cian", V(73.3f, 0, 0), true);
            P(i, "cono_a" + s, "trafico", V(s * 2.6f, .35f, 8), V(.5f, .7f, .5f));
            P(i, "cono_b" + s, "trafico", V(s * 2.6f, .35f, 11), V(.5f, .7f, .5f));
        }
        for (int k = 0; k < 6; k++)
            P(i, "caja" + k, "caja", V(k < 3 ? (k - 1) * .85f : k < 5 ? (k - 3.5f) * .85f : 0, .4f + (k < 3 ? 0 : k < 5 ? .8f : 1.6f), 48), Vector3.one * .8f).masa = 15;
    }

    static void Avioneta(InventoDatos i)
    {
        const string rojo = "#C8322F", crema = "#F1E9D6";
        PiezaDatos F(string id, string tipo, Vector3 pos, Vector3 tam, string color, float masa, Vector3 rot = default, string mat = "plastico") => U(i, "fuselaje", id, tipo, pos, tam, mat, color, rot, masa);
        P(i, "fuselaje", "cilindro", V(0, 1.3f, 0), V(.95f, 3.2f, .95f), "plastico", rojo, Tumbado).masa = 500;
        F("cola", "cono", V(0, 1.3f, -2.9f), V(.95f, 2.6f, .95f), rojo, 60, V(-90, 0, 0));
        F("morro", "cilindro", V(0, 1.3f, 1.75f), V(.9f, .3f, .9f), "#3A4048", 80, Tumbado, "metal");
        var h = F("helice", "helice", V(0, 1.3f, 2.02f), V(2, .2f, 2), crema, 20, Tumbado); h.potencia = 14000; h.control = "avance";
        F("cabina", "cabina", V(0, 1.95f, .15f), V(.75f, .55f, 1.5f), null, 25, default, "cristal");
        foreach (var s in new[] { -1, 1 })
        {
            string l = s < 0 ? "_i" : "_d"; var espejo = V(0, 0, s < 0 ? 180 : 0);
            F("ala" + l, "ala", V(s * 2.35f, 1.15f, .3f), V(3.9f, .13f, 1.7f), crema, 60, espejo);
            F("punta" + l, "luz", V(s * 4.3f, 1.15f, .02f), Vector3.one * .12f, s < 0 ? "rojo" : "verde", 1).potencia = 2;
            F("timon" + l, "ala", V(s * .9f, 1.4f, -3.75f), V(1.5f, .08f, .9f), crema, 12, espejo);
            F("pata" + l, "cubo", V(s * .85f, .78f, .1f), V(.09f, .66f, .09f), "#3A4048", 8);
        }
        F("deriva", "ala", V(0, 1.95f, -3.7f), V(1.3f, .08f, 1.1f), rojo, 10, V(0, 0, 90));
        F("pata_f", "cubo", V(0, .7f, 1.5f), V(.08f, .5f, .08f), "#3A4048", 8);
        foreach (var (id, x, z) in new[] { ("rueda_f", 0f, 1.5f), ("rueda_i", -.85f, .1f - .5f), ("rueda_d", .85f, .1f - .5f) })
        {
            P(i, id, "rueda", V(x, .25f, z), V(.5f, .16f, .5f), null, null, V(0, 0, 90)).masa = 10;
            var c = C(i, "fuselaje", id, "bisagra"); if (id == "rueda_f") c.giro = 35;
        }
        foreach (var p in i.piezas) if (p.id == "pata_i" || p.id == "pata_d") p.pos[2] = -.4f;
    }

    static void Nave(InventoDatos i)
    {
        const string claro = "#D5DCE2", gris = "#7E8893", acento = "#C8322F";
        PiezaDatos F(string id, string tipo, Vector3 pos, Vector3 tam, string color, float masa, Vector3 rot = default, string mat = "plastico") => U(i, "fuselaje", id, tipo, pos, tam, mat, color, rot, masa);
        P(i, "fuselaje", "hexagono", V(0, 1.5f, -.6f), V(1.2f, 3, .9f), "plastico", claro, Tumbado).masa = 900;
        F("morro", "cono", V(0, 1.5f, 2.6f), V(1.1f, 3.4f, .75f), claro, 120, Tumbado);
        F("cabina", "cabina", V(0, 2.05f, .35f), V(.75f, .5f, 1.6f), null, 25, default, "cristal");
        F("robot", "cupula", V(0, 2.1f, -.85f), V(.45f, .35f, .45f), "azul", 10);
        foreach (var s in new[] { -1, 1 })
            foreach (var a in new[] { -1, 1 })
            {
                string l = (s < 0 ? "_i" : "_d") + (a < 0 ? "b" : "a"); float g = s * a * 13;
                F("ala" + l, "ala", V(s * 2.15f, 1.5f + a * .5f, -1.1f), V(3.3f, .1f, 1.8f), claro, 60, V(0, 0, (s < 0 ? 180 : 0) + g));
                F("franja" + l, "cubo", V(s * 1.9f, 1.5f + a * .51f, -1.35f), V(.3f, .13f, 1.1f), acento, 3, V(0, 0, g));
                F("arma" + l, "cilindro", V(s * 3.7f, 1.5f + a * .87f, -.5f), V(.12f, 2.4f, .12f), gris, 8, Tumbado);
                var m = F("motor" + l, "propulsor", V(s * .85f, 1.5f + a * .42f, -1.9f), V(.5f, 1.1f, .5f), gris, 50, Tumbado, "metal"); m.potencia = 11000; m.control = "avance";
            }
        F("elevador", "propulsor", V(0, 1, -.6f), V(.6f, .2f, .6f), gris, 40, default, "metal").potencia = 8000;
        F("pata_f", "cubo", V(0, .85f, 1.3f), V(.09f, .7f, .09f), gris, 8);
        foreach (var s in new[] { -1, 1 }) F("pata" + s, "cubo", V(s * .5f, .85f, -1.5f), V(.09f, .7f, .09f), gris, 8);
        foreach (var (id, x, z) in new[] { ("rueda_f", 0f, 1.3f), ("rueda_i", -.5f, -1.5f), ("rueda_d", .5f, -1.5f) })
        {
            P(i, id, "rueda", V(x, .25f, z), V(.5f, .16f, .5f), null, null, V(0, 0, 90)).masa = 10;
            var c = C(i, "fuselaje", id, "bisagra"); if (id == "rueda_f") c.giro = 35;
        }
    }

    /// Dos empujes laterales para avanzar y girar, a la altura del centro de masas.
    static void Laterales(InventoDatos i, string a, float x, float z, float fuerza, string tipo, Vector3 tam, string color)
    {
        var c = Centro(i);
        foreach (var s in new[] { -1, 1 })
        {
            var p = U(i, a, s < 0 ? "empuje_i" : "empuje_d", tipo, V(s * x, c.y, z), tam, "metal", color, Tumbado, 10);
            p.potencia = fuerza; p.control = s < 0 ? "izquierda" : "derecha";
        }
    }

    static void Helicoptero(InventoDatos i)
    {
        P(i, "fuselaje", "capsula", V(0, 1.45f, 0), V(1.5f, 3.2f, 1.5f), "plastico", "azul", Tumbado).masa = 600;
        U(i, "fuselaje", "ventanal", "cupula", V(0, 1.55f, 1.35f), V(1.3f, .75f, 1.2f), "cristal", null, V(75, 0, 0), 20);
        U(i, "fuselaje", "franja", "cilindro", V(0, 1.45f, -.3f), V(1.53f, .3f, 1.53f), "plastico", "blanco", Tumbado, 5);
        U(i, "fuselaje", "cola", "cilindro", V(0, 1.7f, -2.8f), V(.28f, 3.2f, .28f), "plastico", "azul", Tumbado, 25);
        U(i, "fuselaje", "deriva", "cubo", V(0, 2.2f, -4.25f), V(.08f, 1.1f, .5f), "plastico", "blanco", V(-20, 0, 0), 5);   // no un ala: con ala y motor sería un avión
        var t = U(i, "fuselaje", "rotor_cola", "helice", V(.2f, 1.75f, -4.2f), V(1, .1f, 1), null, "negro", V(0, 0, 90), 3); t.potencia = 0; t.control = "siempre";
        foreach (var s in new[] { -1, 1 })
        {
            U(i, "fuselaje", "patin" + s, "capsula", V(s * .75f, .08f, 0), V(.14f, 2.8f, .14f), "metal", "negro", Tumbado, 12);
            foreach (var z in new[] { -.7f, .7f }) U(i, "fuselaje", "soporte" + s + (z < 0 ? "t" : "f"), "cilindro", V(s * .68f, .5f, z), V(.07f, .85f, .07f), "metal", "negro", V(0, 0, s * 10), 3);
        }
        U(i, "fuselaje", "giro", "estabilizador", V(0, 1.1f, 0), V(.5f, .2f, .5f), null, null, default, 20).potencia = 25000;
        Laterales(i, "fuselaje", .85f, -.4f, 2200, "propulsor", V(.25f, .6f, .25f), "#3A4048");
        var c = Centro(i);
        U(i, "fuselaje", "mastil", "cilindro", V(0, 2.4f, c.z), V(.16f, .6f, .16f), "metal", "negro", default, 10);
        U(i, "fuselaje", "rotor", "helice", V(0, 2.72f, c.z), V(6, .16f, 6), null, "#3A4048", default, 40).potencia = 13000;
    }

    static void Ovni(InventoDatos i)
    {
        P(i, "disco", "cupula", V(0, 1.85f, 0), V(4.2f, .5f, 4.2f), "metal", "#C9D3DC").masa = 200;
        U(i, "disco", "panza", "cupula", V(0, 1.4f, 0), V(4.2f, .4f, 4.2f), "metal", "#8D98A3", V(180, 0, 0), 80);
        U(i, "disco", "borde", "anillo", V(0, 1.6f, 0), V(4.5f, .16f, 4.5f), "metal", "morado", default, 20);
        U(i, "disco", "burbuja", "cupula", V(0, 2.4f, 0), V(1.7f, 1, 1.7f), "cristal", "verde", default, 20);
        U(i, "disco", "marciano", "muneco", V(0, 2.35f, .1f), V(.4f, .85f, .25f), null, "verde", default, 5);
        for (int k = 0; k < 8; k++)
        {
            var q = Quaternion.Euler(0, 45 * k, 0);
            U(i, "disco", "luz" + k, "luz", q * V(0, 1.98f, 1.55f), Vector3.one * .22f, null, k % 2 == 0 ? "cian" : "rosa").potencia = 1;
        }
        foreach (var x in new[] { -1.1f, 1.1f }) foreach (var z in new[] { -1.1f, 1.1f })
            U(i, "disco", "flota" + (x < 0 ? "i" : "d") + (z < 0 ? "t" : "f"), "flotador", V(x, 1.2f, z), V(.7f, .16f, .7f), null, null, default, 5).potencia = 1700;
        U(i, "disco", "giro", "estabilizador", V(0, 1.6f, 0), V(.5f, .2f, .5f), null, null, default, 10).potencia = 15000;
        Laterales(i, "disco", 1.4f, -1, 1300, "propulsor", V(.25f, .4f, .25f), "#3A4048");
        U(i, "disco", "rayo", "propulsor", V(0, 1.15f, 0), V(.8f, .2f, .8f), null, "verde", default, 10).potencia = 5500;
    }

    static void Aerodeslizador(InventoDatos i)
    {
        P(i, "casco", "cubo", V(0, .75f, 0), V(1.9f, .25f, 3.6f), "plastico", "naranja").masa = 200;
        U(i, "casco", "proa", "cilindro", V(0, .75f, 1.8f), V(1.9f, .25f, 1.9f), "plastico", "naranja", default, 30);
        foreach (var s in new[] { -1, 1 }) U(i, "casco", "falda" + s, "capsula", V(s * .95f, .65f, 0), V(.45f, 4, .45f), "goma", null, Tumbado, 15);
        U(i, "casco", "asiento", "asiento", V(0, 1.3f, -.1f), V(.6f, .85f, .6f));
        U(i, "casco", "volante", "volante", V(0, 1.35f, .6f), V(.42f, .06f, .42f), null, null, V(-60, 0, 0));
        U(i, "casco", "parabrisas", "cubo", V(0, 1.3f, 1.05f), V(1.2f, .7f, .05f), "cristal", null, V(-25, 0, 0), 8);
        foreach (var x in new[] { -.7f, .7f }) foreach (var z in new[] { -1.4f, 1.6f })
            U(i, "casco", "flota" + (x < 0 ? "i" : "d") + (z < 0 ? "t" : "f"), "flotador", V(x, .5f, z), V(.7f, .18f, .7f), null, null, default, 8).potencia = 1500;
        U(i, "casco", "giro", "estabilizador", V(0, .95f, -.8f), V(.4f, .15f, .4f), null, null, default, 10).potencia = 6000;
        foreach (var s in new[] { -1, 1 })
        {
            U(i, "casco", "aro" + s, "tubo", V(s * .55f, 1.6f, -1.65f), V(1.1f, .35f, 1.1f), "plastico", "blanco", Tumbado, 6);
            var h = U(i, "casco", "helice" + s, "helice", V(s * .55f, 1.6f, -1.65f), V(.75f, .14f, .75f), null, "#3A4048", Tumbado, 5); h.potencia = 1900; h.control = s < 0 ? "izquierda" : "derecha";
        }
        Faros(i, "casco", .5f, .8f, 2.7f);
    }

    static void Aerostatico(InventoDatos i)
    {
        P(i, "cesta", "tabla", V(0, .75f, 0), V(1.5f, .12f, 1.5f), "madera", "marron").masa = 50;
        foreach (var s in new[] { -1, 1 })
        {
            U(i, "cesta", "lado_x" + s, "cubo", V(s * .72f, 1.25f, 0), V(.07f, .9f, 1.5f), "madera", null, default, 8);
            U(i, "cesta", "lado_z" + s, "cubo", V(0, 1.25f, s * .72f), V(1.36f, .9f, .07f), "madera", null, default, 8);
            foreach (var z in new[] { -1, 1 })
            {
                U(i, "cesta", "pata" + s + z, "cubo", V(s * .6f, .35f, z * .6f), V(.1f, .7f, .1f), "madera", "marron", default, 2);
                U(i, "cesta", "poste" + s + z, "cilindro", V(s * .7f, 1.95f, z * .7f), V(.06f, .6f, .06f), "metal", null, default, 1);
            }
        }
        U(i, "cesta", "viajero", "muneco", V(0, 1.71f, 0), V(.6f, 1.8f, .35f), null, "azul", default, 60);
        U(i, "cesta", "quemador", "propulsor", V(0, .58f, 0), V(.4f, .22f, .4f), null, null, default, 10).potencia = 750;
        P(i, "globo", "globo", V(0, 6.6f, 0), Vector3.one * 5, null, "rojo").masa = 30;
        // Compensa casi todo el peso: al soltar Espacio baja despacio.
        i.piezas[i.piezas.Count - 1].potencia = 1600;
        U(i, "globo", "franja", "anillo", V(0, 6.6f, 0), V(5.15f, .5f, 5.15f), "espuma", "amarillo", default, 3);
        foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) C(i, "globo", "poste" + x + z, "cuerda");
    }
}
