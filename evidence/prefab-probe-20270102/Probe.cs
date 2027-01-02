using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System; using System.Globalization; using System.IO; using System.Text;
public static class Probe {
  static StringBuilder log = new StringBuilder();
  static void L(string s){ log.AppendLine(s); Debug.Log(s); }
  static GameObject Child(Transform p,string n){ var g=new GameObject(n); g.transform.SetParent(p,false); return g; }
  static Transform Find(Transform r,string n){ if(r.name==n) return r; foreach(Transform c in r){ var f=Find(c,n); if(f) return f; } return null; }
  static void Dump(Transform t,int d){
    var sb=new StringBuilder(); sb.Append(new string(' ',d*2)).Append(t.name).Append(" pos=").Append(t.localPosition.ToString("R"));
    foreach(var c in t.GetComponents<Component>()){
      if(c is BoxCollider b) sb.Append(" [Box size=").Append(b.size.ToString("R")).Append("]");
      else if(c is SphereCollider s) sb.Append(" [Sphere r=").Append(s.radius.ToString("R")).Append("]");
      else if(c is Rigidbody rb) sb.Append(" [Rigidbody mass=").Append(rb.mass.ToString("R")).Append("]");
      else if(!(c is Transform)) sb.Append(" [").Append(c.GetType().Name).Append("]");
    }
    L(sb.ToString());
    foreach(Transform c in t) Dump(c,d+1);
  }
  [Serializable] class FWrap{ public float f; public double d; }
  public static void Run(){
    // numeric types first
    float f=0.1f; double widened=f;
    L("NUM float32 0.1f widened G17=" + widened.ToString("G17",CultureInfo.InvariantCulture));
    L("NUM float32 G9=" + f.ToString("G9",CultureInfo.InvariantCulture) + " R=" + f.ToString("R",CultureInfo.InvariantCulture));
    L("NUM JsonUtility float+double: " + JsonUtility.ToJson(new FWrap{f=f,d=widened}));
    float v=1f/3f; L("NUM 1/3f widened G17=" + ((double)v).ToString("G17",CultureInfo.InvariantCulture) + " JsonUtility=" + JsonUtility.ToJson(new FWrap{f=v,d=v}));
    // Inner prefab
    var innerRoot=new GameObject("InnerRoot");
    var a=Child(innerRoot.transform,"A"); a.AddComponent<BoxCollider>().size=Vector3.one; a.AddComponent<SphereCollider>().radius=0.5f;
    var b=Child(innerRoot.transform,"B"); b.AddComponent<BoxCollider>().size=new Vector3(2,2,2);
    var inner=PrefabUtility.SaveAsPrefabAsset(innerRoot,"Assets/Prefabs/Inner.prefab");
    UnityEngine.Object.DestroyImmediate(innerRoot);
    // Mid prefab: nested inner instance + overrides
    var midRoot=new GameObject("MidRoot");
    var innerInst=(GameObject)PrefabUtility.InstantiatePrefab(inner, midRoot.transform);
    var aMid=Find(innerInst.transform,"A"); aMid.localPosition=new Vector3(2,0,0);
    UnityEngine.Object.DestroyImmediate(aMid.GetComponent<SphereCollider>()); // removed component (mid layer)
    Child(innerInst.transform,"C"); // added GO (mid layer), appended
    var mid=PrefabUtility.SaveAsPrefabAsset(midRoot,"Assets/Prefabs/Mid.prefab");
    UnityEngine.Object.DestroyImmediate(midRoot);
    // Scene: instance of Mid + outer overrides
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    var inst=(GameObject)PrefabUtility.InstantiatePrefab(mid);
    var aOut=Find(inst.transform,"A"); aOut.localPosition=new Vector3(3,0,0); // outer vs mid property
    UnityEngine.Object.DestroyImmediate(aOut.GetComponent<BoxCollider>()); // removed (outer)
    var newBox=aOut.gameObject.AddComponent<BoxCollider>(); newBox.size=new Vector3(9,9,9); // added same type
    var innerT=Find(inst.transform,"Inner");
    var dGo=Child(innerT,"D"); dGo.transform.SetSiblingIndex(0); // added GO at front
    var bOut=Find(inst.transform,"B"); bOut.gameObject.AddComponent<Rigidbody>().mass=7f; // added component
    EditorSceneManager.SaveScene(scene,"Assets/Scenes/Probe.unity");
    L("=== hierarchy before reload ==="); Dump(inst.transform,0);
    // reload scene fresh
    EditorSceneManager.OpenScene("Assets/Scenes/Probe.unity",OpenSceneMode.Single);
    L("=== hierarchy after reload ===");
    foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) Dump(root.transform,0);
    File.WriteAllText("/tmp/prefab-probe/result.txt",log.ToString());
    EditorApplication.Exit(0);
  }
}
