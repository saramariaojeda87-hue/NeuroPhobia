using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class FinalReviewVisuals
{
    public static void Capture()
    {
        string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../CapturasRevisionFinal"));
        Directory.CreateDirectory(directory);
        foreach(string scene in new[]{"Nivel1","Nivel2","Nivel3","Nivel4","Nivel5"})
        {
            EditorSceneManager.OpenScene("Assets/Scenes/"+scene+".unity",OpenSceneMode.Single);
            var selector=Object.FindFirstObjectByType<NeuroPhobiaControlModeSelector>();
            var camera=selector.desktopCamera;
            var render=new RenderTexture(1280,720,24);
            var old=camera.targetTexture;
            var previous=RenderTexture.active;
            camera.targetTexture=render;
            camera.Render();
            RenderTexture.active=render;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
            File.WriteAllBytes(Path.Combine(directory,scene+"_Ambiente_Editor.png"),image.EncodeToPNG());
            camera.targetTexture=old; RenderTexture.active=previous;
            Object.DestroyImmediate(image); Object.DestroyImmediate(render);
        }
    }
}

