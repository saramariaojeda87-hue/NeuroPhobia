using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
public class FinalReviewSmokeTests
{
    static Type T(string name) => Assembly.Load("Assembly-CSharp").GetType(name,true);
    static Component Find(string type) => UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(c=>c.GetType().Name==type);
    [UnityTest] public IEnumerator MainMenuLoads() => Smoke("MainMenu","NeuroPhobiaMainMenuModern");
    [UnityTest] public IEnumerator Nivel1Loads() => Smoke("Nivel1","Level1SequentialGazeFlow");
    [UnityTest] public IEnumerator Nivel2Loads() => Smoke("Nivel2","NeuroPhobiaLevel2StableGaze");
    [UnityTest] public IEnumerator Nivel3Loads() => Smoke("Nivel3","FinalBasementCheckpoints");
    [UnityTest] public IEnumerator Nivel4Loads() => Smoke("Nivel4","FinalTerrariumSession");
    [UnityTest] public IEnumerator Nivel5Loads() => Smoke("Nivel5","FinalDomesticSession");
    static IEnumerator Smoke(string scene,string critical)
    {
        Time.timeScale=1;
        yield return SceneManager.LoadSceneAsync(scene);
        yield return null; yield return null;
        var selector=Find("NeuroPhobiaControlModeSelector");
        Assert.NotNull(selector,"Selector PC/RV");
        selector.GetType().GetMethod("SelectComputer").Invoke(selector,null);
        yield return new WaitForSecondsRealtime(.5f);
        Assert.NotNull(Find(critical),critical);
        var camera=(Camera)selector.GetType().GetProperty("ActiveGameplayCamera").GetValue(selector);
        Assert.IsTrue(camera && camera.isActiveAndEnabled,"Cámara PC activa");
        Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l=>l.isActiveAndEnabled));
        Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.isActiveAndEnabled));
        Assert.IsTrue(UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Any(c=>c.isActiveAndEnabled),"HUD visible");
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "../CapturasRevisionFinal"));
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(Application.dataPath,"../CapturasRevisionFinal/"+scene+"_PC_Automatica.png")));
        yield return null;
        // El runner de Unity mantiene su detección predeterminada de errores y excepciones.
    }
    [UnityTest] public IEnumerator DomesticTasksSaveReportLocally()
    {
        yield return SceneManager.LoadSceneAsync("Nivel5");
        yield return null; yield return null;
        var manager=Find("TaskManager"); Assert.NotNull(manager);
        var targets=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(c=>c.GetType().Name=="FinalDomesticTask").ToArray();
        Assert.AreEqual(4,targets.Length);
        foreach(var target in targets)
        {
            var type=target.GetType();
            string id=(string)type.GetField("taskId").GetValue(target);
            if(id=="TASK_WINDOW")
            {
                var observe=type.GetMethod("Observe");
                observe.Invoke(target,new object[]{true,4f,manager});
                Assert.IsFalse((bool)type.GetProperty("Completed").GetValue(target));
                observe.Invoke(target,new object[]{false,0f,manager});
                observe.Invoke(target,new object[]{true,1f,manager});
                Assert.IsFalse((bool)type.GetProperty("Completed").GetValue(target),"La mirada debe ser continua");
                observe.Invoke(target,new object[]{true,4f,manager});
            }
            else
            {
                type.GetMethod("Interact").Invoke(target,new object[]{manager});
                Assert.IsTrue((bool)type.GetProperty("Activated").GetValue(target));
                type.GetMethod("Interact").Invoke(target,new object[]{manager});
                Assert.IsTrue((bool)type.GetProperty("Activated").GetValue(target),"Una tarea ya completada conserva su estado (contrato final de Nivel5)");
            }
            Assert.IsTrue((bool)type.GetProperty("Completed").GetValue(target));
        }
        yield return null;
        var session=T("SessionManager").GetProperty("Instance").GetValue(null);
        string idValue=(string)T("SessionManager").GetProperty("SessionId").GetValue(session);
        string path=Path.Combine(Application.persistentDataPath,"session_"+idValue+".json");
        Assert.IsTrue(File.Exists(path),"Reporte local tras finalizar las cuatro tareas");
        StringAssert.Contains("TASK_WINDOW",File.ReadAllText(path));
        Assert.AreEqual("SESSION_END",T("GameStateManager").GetProperty("CurrentState").GetValue(null).ToString());
        // El runner de Unity mantiene su detección predeterminada de errores y excepciones.
    }
}

