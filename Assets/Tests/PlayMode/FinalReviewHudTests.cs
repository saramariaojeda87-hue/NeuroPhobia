using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Pruebas del componente HUD real con poses controladas por código.
/// No inicializa OpenXR ni afirma validar hardware o el pipeline del XR Device Simulator.</summary>
public class FinalReviewHudTests
{
    MonoBehaviour selector;
    Camera camera;
    Canvas canvas;
    Type selectorType;
    [UnitySetUp] public IEnumerator LoadMenu()
    {
        Time.timeScale=1;
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null; yield return null;
        selector=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(c=>c.GetType().Name=="NeuroPhobiaControlModeSelector");
        selectorType=selector.GetType();
        selectorType.GetMethod("ShowSelector").Invoke(selector,null);
        selectorType.GetMethod("SelectComputer").Invoke(selector,null);
        camera=(Camera)selectorType.GetProperty("ActiveGameplayCamera").GetValue(selector);
        canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c=>c.name=="NP_UI_Menu_Moderno");
        yield return null;
    }
    void SetMode(string name) => selectorType.GetProperty("CurrentMode").SetValue(selector,Enum.Parse(selectorType.GetNestedType("ControlMode"),name));
    IEnumerator EnterVR()
    {
        camera.transform.rotation=Quaternion.identity;
        SetMode("VirtualReality");
        yield return null; yield return null;
        Assert.AreEqual(RenderMode.WorldSpace,canvas.renderMode);
        Assert.That(Vector3.Distance(camera.transform.position,canvas.transform.position),Is.EqualTo(2f).Within(.01f));
    }
    [UnityTest] public IEnumerator PCUsesOverlayAnd1920Scaler()
    {
        Assert.AreEqual(RenderMode.ScreenSpaceOverlay,canvas.renderMode);
        var scaler=canvas.GetComponents<MonoBehaviour>().First(c=>c.GetType().Name=="CanvasScaler");
        Assert.AreEqual(new Vector2(1920,1080),scaler.GetType().GetProperty("referenceResolution").GetValue(scaler));
        Assert.AreEqual("ScaleWithScreenSize",scaler.GetType().GetProperty("uiScaleMode").GetValue(scaler).ToString());
        Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l=>l.isActiveAndEnabled));
        yield return null;
    }
    [UnityTest] public IEnumerator SmallHeadRotationsDoNotRotateHud()
    {
        yield return EnterVR();
        Quaternion initial=canvas.transform.rotation;
        foreach(float angle in new[]{2f,-4f,15f,40f,64f})
        {
            camera.transform.rotation=Quaternion.Euler(0,angle,0);
            yield return null; yield return null;
            Assert.That(Quaternion.Angle(initial,canvas.transform.rotation),Is.LessThan(.1f));
        }
    }
    [UnityTest] public IEnumerator OffCenterMenuButtonRemainsReachableByGaze()
    {
        yield return EnterVR();
        var button=canvas.GetComponentsInChildren<MonoBehaviour>().First(c=>c.GetType().Name=="Button" && c.gameObject.activeInHierarchy &&
            Vector3.Angle(camera.transform.forward,c.transform.position-camera.transform.position)>3f &&
            Vector3.Angle(camera.transform.forward,c.transform.position-camera.transform.position)<55f);
        var rect=(RectTransform)button.transform;
        Vector3 center=rect.TransformPoint(rect.rect.center);
        Quaternion panelRotation=canvas.transform.rotation;
        camera.transform.LookAt(center);
        yield return null; yield return null;
        Assert.That(Quaternion.Angle(panelRotation,canvas.transform.rotation),Is.LessThan(.1f));
        var ray=new Ray(camera.transform.position,camera.transform.forward);
        Assert.IsTrue(new Plane(rect.forward,rect.position).Raycast(ray,out float distance));
        Assert.IsTrue(rect.rect.Contains(rect.InverseTransformPoint(ray.GetPoint(distance))));
    }
    [UnityTest] public IEnumerator RecenterOnlyAfterComfortThreshold()
    {
        yield return EnterVR();
        camera.transform.rotation=Quaternion.Euler(0,66,0);
        yield return null; yield return null;
        Assert.That(Quaternion.Angle(camera.transform.rotation,canvas.transform.rotation),Is.LessThan(.1f));
        Quaternion recentered=canvas.transform.rotation;
        camera.transform.rotation=Quaternion.Euler(0,68,0);
        yield return null; yield return null;
        Assert.That(Quaternion.Angle(recentered,canvas.transform.rotation),Is.LessThan(.1f));
        selectorType.GetMethod("ShowSelector").Invoke(selector,null);
        selectorType.GetMethod("SelectComputer").Invoke(selector,null);
        yield return null; yield return null;
        Assert.AreEqual(RenderMode.ScreenSpaceOverlay,canvas.renderMode);
        Assert.That(Vector3.Distance(Vector3.one,canvas.transform.localScale),Is.LessThan(.001f));
    }
}

