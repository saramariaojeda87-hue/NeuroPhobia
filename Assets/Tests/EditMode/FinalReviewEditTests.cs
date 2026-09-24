using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
public class FinalReviewEditTests
{
    static Type T(string name) => Assembly.Load("Assembly-CSharp").GetType(name,true);
    static object Invoke(object obj,string method,params object[] args) => obj.GetType().GetMethod(method).Invoke(obj,args);
    [Test] public void SessionReport_RoundTripPreservesMetrics()
    {
        object report=Activator.CreateInstance(T("SessionReport"));
        T("SessionReport").GetField("sessionId").SetValue(report,"revision-test");
        T("SessionReport").GetField("phobiaGrade").SetValue(report,3);
        object metric=Activator.CreateInstance(T("LevelMetrics"));
        T("LevelMetrics").GetField("level").SetValue(metric,4);
        T("LevelMetrics").GetField("handContactDuration").SetValue(metric,10f);
        ((IList)T("SessionReport").GetField("levelMetrics").GetValue(report)).Add(metric);
        string json=JsonUtility.ToJson(report);
        object restored=JsonUtility.FromJson(json,T("SessionReport"));
        Assert.AreEqual("revision-test",T("SessionReport").GetField("sessionId").GetValue(restored));
        var levels=(IList)T("SessionReport").GetField("levelMetrics").GetValue(restored);
        Assert.AreEqual(1,levels.Count);
        Assert.AreEqual(10f,T("LevelMetrics").GetField("handContactDuration").GetValue(levels[0]));
    }
    [TestCase(-2,"Nivel1")][TestCase(1,"Nivel1")][TestCase(3,"Nivel3")][TestCase(5,"Nivel5")][TestCase(8,"Nivel5")]
    public void LevelNamesAreBounded(int level,string expected) => Assert.AreEqual(expected,T("LevelManager").GetMethod("ResolveLevelScene").Invoke(null,new object[]{level}));
    [TestCase(0,1)][TestCase(3,3)][TestCase(9,5)]
    public void SpiderCountIsBounded(int grade,int count) => Assert.AreEqual(count,T("SpawnManager").GetMethod("CountForGrade").Invoke(null,new object[]{grade}));
    [Test] public void TaskManager_RejectsUnknownIdsAndDuplicateCompletions()
    {
        var go=new GameObject("test");
        try {
            var metrics=go.AddComponent(T("MetricsCollector"));
            var tasks=go.AddComponent(T("TaskManager"));
            T("TaskManager").GetField("metricsCollector").SetValue(tasks,metrics);
            CollectionAssert.AreEquivalent(new[]{"TASK_LAMP","TASK_DOOR","TASK_FRIDGE","TASK_WINDOW"},(IEnumerable)T("TaskManager").GetField("requiredTasks").GetValue(tasks));
            Invoke(tasks,"CompleteTask","INVALID"); Invoke(tasks,"CompleteTask","TASK_LAMP"); Invoke(tasks,"CompleteTask","TASK_LAMP");
            var built=Invoke(metrics,"BuildMetrics",false);
            CollectionAssert.AreEqual(new[]{"TASK_LAMP"},(IEnumerable)T("LevelMetrics").GetField("taskCompletions").GetValue(built));
        } finally { UnityEngine.Object.DestroyImmediate(go); }
    }
    [Test] public void Metrics_ContactClampsNegativeValuesAndCopiesLists()
    {
        var go=new GameObject("metrics");
        try {
            var metrics=go.AddComponent(T("MetricsCollector"));
            Invoke(metrics,"AddHandContactTime",-3f); Invoke(metrics,"AddHandContactTime",2f);
            Invoke(metrics,"RegisterHandWithdrawal");
            var first=Invoke(metrics,"BuildMetrics",false);
            Invoke(metrics,"RegisterTaskCompletion","TASK_DOOR");
            Assert.AreEqual(2f,T("LevelMetrics").GetField("handContactDuration").GetValue(first));
            Assert.AreEqual(1,T("LevelMetrics").GetField("handWithdrawals").GetValue(first));
            Assert.AreEqual(0,((IList)T("LevelMetrics").GetField("taskCompletions").GetValue(first)).Count);
        } finally { UnityEngine.Object.DestroyImmediate(go); }
    }
}

