using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Genera la escena, los materiales y la configuración gráfica. Menú: Jarvis.
public static class Configurar
{
    const string Escena = "Assets/Escenas/Laboratorio.unity";

    [MenuItem("Jarvis/Regenerar escena del laboratorio")]
    public static void Todo()
    {
        foreach (var d in new[] { "Assets/Escenas", "Assets/Resources", "Assets/Graficos" }) Directory.CreateDirectory(d);
        AssetDatabase.Refresh();

        var rend = Asset(ScriptableObject.CreateInstance<UniversalRendererData>(), "Assets/Graficos/Renderer.asset");
        rend.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        EditorUtility.SetDirty(rend);
        var urp = Asset(UniversalRenderPipelineAsset.Create(rend), "Assets/Graficos/URP.asset");
        urp.supportsHDR = true; urp.msaaSampleCount = 4; urp.shadowDistance = 70;
        EditorUtility.SetDirty(urp);
        GraphicsSettings.defaultRenderPipeline = urp;
        for (int q = 0; q < QualitySettings.names.Length; q++) { QualitySettings.SetQualityLevel(q, false); QualitySettings.renderPipeline = urp; }

        var bas = Asset(new Material(Shader.Find("Universal Render Pipeline/Lit")), "Assets/Resources/Base.mat");
        bas.EnableKeyword("_EMISSION"); bas.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        Asset(new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")), "Assets/Resources/Linea.mat");
        Cristal();

        var tex = Rejilla();
        var piso = Asset(new Material(Shader.Find("Universal Render Pipeline/Lit")), "Assets/Graficos/Piso.mat");
        piso.SetTexture("_BaseMap", tex); piso.SetTextureScale("_BaseMap", new Vector2(1500, 1500));
        piso.SetTexture("_EmissionMap", tex); piso.SetColor("_EmissionColor", new Color(.05f, .22f, .28f)); piso.EnableKeyword("_EMISSION");
        piso.SetTextureScale("_EmissionMap", new Vector2(1500, 1500)); piso.SetFloat("_Smoothness", .35f);

        var perfil = Asset(ScriptableObject.CreateInstance<VolumeProfile>(), "Assets/Graficos/Post.asset");
        var bloom = perfil.Add<Bloom>(true); bloom.threshold.value = 1.1f; bloom.intensity.value = .7f; bloom.scatter.value = .6f;
        var tono = perfil.Add<Tonemapping>(true); tono.mode.value = TonemappingMode.ACES;
        var vin = perfil.Add<Vignette>(true); vin.intensity.value = .25f;
        foreach (var c in perfil.components) AssetDatabase.AddObjectToAsset(c, perfil);
        EditorUtility.SetDirty(perfil);

        var esc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var fondo = new Color(.035f, .06f, .085f);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.42f, .52f, .62f); RenderSettings.ambientEquatorColor = new Color(.28f, .34f, .4f); RenderSettings.ambientGroundColor = new Color(.12f, .14f, .17f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = fondo; RenderSettings.fogStartDistance = 45; RenderSettings.fogEndDistance = 160;

        var cam = new GameObject("Camara", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = fondo; cam.farClipPlane = 400; cam.nearClipPlane = .05f;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.transform.SetPositionAndRotation(new Vector3(6, 5, -8), Quaternion.Euler(25, -35, 0));

        var sol = new GameObject("Luz principal").AddComponent<Light>();
        sol.type = LightType.Directional; sol.intensity = 1.6f; sol.color = new Color(1, .96f, .9f); sol.shadows = LightShadows.Soft;
        sol.transform.rotation = Quaternion.Euler(50, -20, 0);

        var suelo = new GameObject("Suelo");
        suelo.transform.position = Vector3.down * 5; suelo.transform.localScale = new Vector3(6000, 10, 6000);
        suelo.AddComponent<BoxCollider>();   // con grosor: los objetos rápidos no lo atraviesan
        var vis = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.DestroyImmediate(vis.GetComponent<Collider>());
        vis.name = "Rejilla"; vis.transform.localScale = Vector3.one * 600; vis.GetComponent<MeshRenderer>().sharedMaterial = piso;

        var vol = new GameObject("Efectos").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = perfil;

        new GameObject("Taller").AddComponent<Taller>();
        var lab = new GameObject("Laboratorio");
        var jar = lab.AddComponent<Jarvis>();
        lab.AddComponent<Interfaz>().jarvis = jar;
        lab.AddComponent<Constructor>();
        lab.AddComponent<Prueba>();
        EditorSceneManager.SaveScene(esc, Escena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Escena, true) };

        PlayerSettings.companyName = "JarvisLab"; PlayerSettings.productName = "JarvisLab";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
        PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Disabled);
        // Entrada clásica (Input Manager).
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var ent = ps.FindProperty("activeInputHandler"); if (ent != null) { ent.intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo(); }
        AssetDatabase.SaveAssets();
        Debug.Log("CONFIGURADO");
    }

    /// Como Base, pero transparente.
    static void Cristal()
    {
        const string ruta = "Assets/Resources/Cristal.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(ruta)) return;
        var m = Asset(new Material(Shader.Find("Universal Render Pipeline/Lit")), ruta);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_BlendModePreserveSpecular", 0); m.SetFloat("_ZWrite", 0); m.SetFloat("_Smoothness", .95f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("SHADOWCASTER", false);
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
    }

    [MenuItem("Jarvis/Compilar ejecutable para Windows")]
    public static void Compilar()
    {
        Cristal();
        var r = BuildPipeline.BuildPlayer(new[] { Escena }, "Build/JarvisLab.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("COMPILACION " + r.summary.result + " errores=" + r.summary.totalErrors);
        if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    static T Asset<T>(T o, string ruta) where T : Object
    {
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(o, ruta);
        return o;
    }

    static Texture2D Rejilla()
    {
        const int n = 256; const string ruta = "Assets/Graficos/Rejilla.png";
        var t = new Texture2D(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Un azulejo son 4 m: línea fuerte en el borde y fina cada metro.
                bool g = x < 2 || y < 2, f = x % 64 < 1 || y % 64 < 1;
                t.SetPixel(x, y, g ? new Color(.25f, .75f, .9f) : f ? new Color(.12f, .3f, .38f) : new Color(.055f, .08f, .1f));
            }
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        AssetDatabase.ImportAsset(ruta);
        var i = (TextureImporter)AssetImporter.GetAtPath(ruta); i.anisoLevel = 16; i.wrapMode = TextureWrapMode.Repeat; i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }
}
