using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Exporta el ejecutable de Windows con la escena de la FICCT (Build/Windows/SimulacroFICCT.exe).
public static class ConstruirBuild
{
    [MenuItem("Tools/Construir ejecutable Windows")]
    public static void Windows()
    {
        var opciones = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/FICCT_PlantaBaja.unity" },
            locationPathName = "Build/Windows/SimulacroFICCT.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        PlayerSettings.productName = "Simulacro de incendio FICCT";
        BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
        Debug.Log("FICCT build: " + reporte.summary.result + ", " + (reporte.summary.totalSize / (1024 * 1024)) + " MB, " + reporte.summary.totalErrors + " errores");
    }
}
