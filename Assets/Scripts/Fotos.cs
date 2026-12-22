using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Fotos de piezas, uniones, ejemplos e inventos para los botones. Se hacen con la propia pieza, en un "estudio" muy por encima
/// del laboratorio, la primera vez que hacen falta: así siempre coinciden con lo que se construye.
public class Fotos : MonoBehaviour
{
    const int Lado = 160;
    static readonly Vector3 Estudio = new Vector3(0, 3000, 0);
    static readonly Dictionary<string, Texture2D> hechas = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Func<InventoDatos>> cola = new Dictionary<string, Func<InventoDatos>>();
    Camera cam; Light sol;

    public static int Pendientes => cola.Count;

    /// La foto si ya está; si no, la encarga y devuelve null.
    static Texture Pedir(string clave, Func<InventoDatos> datos)
    {
        if (hechas.TryGetValue(clave, out var t)) return t;
        cola[clave] = datos;
        return null;
    }

    public static Texture DePieza(string tipo) => Pedir("pieza " + tipo, () => Suelta(tipo));
    public static Texture DeEjemplo(string n) => Pedir("ejemplo " + n, () =>
    {
        var i = Plantillas.Crear(n);
        if (n == "salto") i.piezas.RemoveAll(p => p.pos[2] > 30);   // las cajas del final la dejarían diminuta
        return i;
    });
    public static Texture DeUnion(string tipo) => Pedir("union " + tipo, () => Union(tipo));
    public static Texture DeInvento(string n) => Pedir("invento " + n + Taller.Fecha(n), () => Taller.Leer(n));

    static InventoDatos Suelta(string tipo) { var i = new InventoDatos(); var p = Catalogo.Nueva(tipo); p.id = tipo; if (tipo == "rueda" || tipo == "todoterreno" || tipo == "engranaje" || tipo == "volante" || tipo == "helice" || tipo == "anillo") p.rot = new[] { 0f, 0, 70 }; if (tipo == "canon") p.rot = new[] { 65f, 0, 0 }; i.piezas.Add(p); return i; }

    static InventoDatos Union(string tipo)
    {
        var i = new InventoDatos();
        void P(string t, float x, float y, float z, float sx, float sy, float sz, string color, float rz = 0)
        { var p = Catalogo.Nueva(t); p.id = "p" + i.piezas.Count; p.pos = new[] { x, y, z }; p.tam = new[] { sx, sy, sz }; p.rot = new[] { 0, 0, rz }; p.color = color; p.material = "plastico"; i.piezas.Add(p); }
        switch (tipo)
        {
            case "fijo": P("cubo", 0, 0, 0, 1, 1, 1, "cian"); P("cubo", 0, 1, 0, 1, 1, 1, "naranja"); break;
            case "bisagra": P("cubo", -.6f, 0, 0, .3f, 2, .3f, "gris"); P("cilindro", -.38f, 0, .1f, .16f, 2, .16f, "dorado"); P("puerta", .15f, 0, .1f, .95f, 1.9f, .12f, "naranja"); break;
            case "motor": P("cubo", 0, 0, -.1f, .7f, .7f, 1, "gris"); P("rueda", .6f, 0, 0, 1.4f, .4f, 1.4f, "negro", 90); break;
            case "resorte": P("cubo", 0, -.9f, 0, 1, .3f, 1, "gris"); for (int k = 0; k < 6; k++) P("anillo", 0, -.62f + k * .22f, 0, .8f, .1f, .8f, "verde", 8); P("cubo", 0, .75f, 0, 1, .3f, 1, "naranja"); break;
            case "cuerda": P("cubo", 0, 1.1f, 0, .9f, .25f, .9f, "gris"); P("cilindro", 0, .3f, 0, .07f, 1.6f, .07f, "marron"); P("esfera", 0, -.7f, 0, .9f, .9f, .9f, "naranja"); break;
            case "piston": P("cilindro", 0, -.6f, 0, .8f, 1, .8f, "gris"); P("cilindro", 0, .2f, 0, .35f, 1, .35f, "blanco"); P("cubo", 0, .8f, 0, 1.1f, .25f, 1.1f, "naranja"); break;
        }
        return i;
    }

    void Update()
    {
        // Pocas por fotograma, para que abrir un panel no dé tirones.
        float hasta = Time.realtimeSinceStartup + .012f;
        while (cola.Count > 0 && Time.realtimeSinceStartup < hasta)
        {
            var c = cola.First(); cola.Remove(c.Key);
            Texture2D t = null;
            try { t = Hacer(c.Value()); } catch (Exception e) { Debug.LogWarning("Sin foto de " + c.Key + ": " + e.Message); }
            hechas[c.Key] = t ? t : Texture2D.blackTexture;
        }
    }

    Texture2D Hacer(InventoDatos inv)
    {
        if (!cam)
        {
            cam = new GameObject("camara de fotos").AddComponent<Camera>(); cam.transform.SetParent(transform, false);
            cam.enabled = false; cam.fieldOfView = 26; cam.nearClipPlane = .05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.allowHDR = false;   // fondo transparente
            sol = FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
        }
        var grupo = new GameObject("foto"); var rt = RenderTexture.GetTemporary(Lado, Lado, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        bool niebla = RenderSettings.fog; var giroSol = sol ? sol.transform.rotation : default;
        try
        {
            foreach (var d in inv.piezas)
            {
                if (!Taller.Validar(d, new List<string>())) continue;
                d.pos = new[] { d.pos[0] + Estudio.x, d.pos[1] + Estudio.y, d.pos[2] + Estudio.z };
                Pieza.Crear(d, grupo.transform);
            }
            foreach (var l in grupo.GetComponentsInChildren<Light>()) l.enabled = false;
            if (inv.piezas.Count == 1) foreach (var p in grupo.GetComponentsInChildren<Pieza>()) p.Encendida();
            var vistas = grupo.GetComponentsInChildren<Renderer>();
            if (vistas.Length == 0) return null;
            var b = vistas[0].bounds; foreach (var r in vistas) b.Encapsulate(r.bounds);
            // De frente y un poco de lado; lo que sube hacia delante se entiende mejor desde atrás.
            bool detras = inv.piezas.Count == 1 && (inv.piezas[0].tipo == "rampa" || inv.piezas[0].tipo == "escalera" || inv.piezas[0].tipo == "cinta") || Plantillas.DeCara(inv.nombre);
            float yaw = detras ? 35 : 215; var giro = Quaternion.Euler(20, yaw, 0); var al = Quaternion.Inverse(giro);
            // Encuadre ajustado a cada pieza, no a la caja que las contiene a todas.
            var puntos = new List<Vector3>();
            foreach (var r in vistas)
                for (int k = 0; k < 8; k++)
                    puntos.Add(al * (r.transform.TransformPoint(r.localBounds.center + Vector3.Scale(r.localBounds.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1))) - b.center));
            Vector3 min = puntos.Aggregate(Vector3.Min), max = puntos.Aggregate(Vector3.Max), medio = (min + max) / 2; medio.z = 0;
            float abre = Mathf.Tan(cam.fieldOfView / 2 * Mathf.Deg2Rad), dist = puntos.Max(q => Mathf.Max(Mathf.Abs(q.x - medio.x), Mathf.Abs(q.y - medio.y)) * 1.04f / abre - q.z);
            cam.transform.SetPositionAndRotation(b.center + giro * (medio + Vector3.back * dist), giro);
            cam.farClipPlane = dist + max.z + 10; cam.targetTexture = rt; cam.aspect = 1;
            RenderSettings.fog = false; if (sol) sol.transform.rotation = Quaternion.Euler(42, yaw + 28, 0);
            cam.Render();
            var antes = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            t.ReadPixels(new Rect(0, 0, Lado, Lado), 0, 0); t.Apply(false, true);
            RenderTexture.active = antes;
            return t;
        }
        finally
        {
            RenderSettings.fog = niebla; if (sol) sol.transform.rotation = giroSol;
            cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
            DestroyImmediate(grupo);
        }
    }
}
