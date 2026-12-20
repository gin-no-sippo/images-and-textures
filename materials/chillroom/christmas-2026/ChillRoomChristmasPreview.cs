using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class ChillRoomChristmasPreview {
 const string Src="Assets/Gaen/JPIntegrated/ChillRoom Doppel Quality Safe Active Release.unity";
 const string Root="Assets/Gaen/SeasonalChristmas";
 const string Preview=Root+"/ChillRoom Christmas Preview V4.unity";
 const string Vendor="Assets/Revolving Pizza Games/Christmas Props/";
 static readonly Dictionary<Texture2D,Texture2D> Textures=new Dictionary<Texture2D,Texture2D>();
 static readonly Dictionary<Material,Material> Materials=new Dictionary<Material,Material>();
 static T Asset<T>(string filter,string suffix) where T:UnityEngine.Object {
  var paths=AssetDatabase.FindAssets(filter,new[]{Vendor.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath).Where(x=>x.EndsWith("/"+suffix,StringComparison.Ordinal)).ToArray();
  if(paths.Length!=1) throw new Exception("Expected exactly one owned pack asset: "+suffix);
  return AssetDatabase.LoadAssetAtPath<T>(paths[0]);
 }
 static Texture2D TextureVariant(Texture2D raw) {
  Texture2D v;if(Textures.TryGetValue(raw,out v))return v;
  var input=AssetDatabase.GetAssetPath(raw);
  var dest=Root+"/Variants/Filtered_"+System.IO.Path.GetFileName(input);
  if(!AssetDatabase.LoadAssetAtPath<Texture2D>(dest)&&!AssetDatabase.CopyAsset(input,dest))throw new Exception("Copy failed: "+input);
  var imp=(TextureImporter)AssetImporter.GetAtPath(dest);
  var mipAlpha=imp.alphaSource!=TextureImporterAlphaSource.None && raw.name.IndexOf("Leaves",StringComparison.OrdinalIgnoreCase)>=0 && raw.name.IndexOf("Emiss",StringComparison.OrdinalIgnoreCase)<0;
  imp.maxTextureSize=256;imp.mipmapEnabled=true; imp.mipMapsPreserveCoverage=mipAlpha; if(mipAlpha)imp.alphaTestReferenceValue=.5f;
  imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=2;imp.textureCompression=TextureImporterCompression.CompressedHQ;
  imp.SaveAndReimport();v=AssetDatabase.LoadAssetAtPath<Texture2D>(dest);Textures[raw]=v;return v;
 }
 static Material Finish(Material m) {
  Material v;if(Materials.TryGetValue(m,out v))return v;
  var path=Root+"/Variants/Chill_"+m.name+".mat";
  v=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!v){v=new Material(m); AssetDatabase.CreateAsset(v,path);}
  foreach(var prop in m.GetTexturePropertyNames()) if(m.GetTexture(prop) is Texture2D t) v.SetTexture(prop,TextureVariant(t));
  if(v.HasProperty("_EmissionMap")&&v.GetTexture("_EmissionMap")&&v.HasProperty("_EmissionColor"))
   v.SetColor("_EmissionColor",new Color(.85f,.67f,.43f,1f));
  if(v.HasProperty("_Glossiness")&&m.name=="CP_Props") { v.SetFloat("_Glossiness",.30f); if(v.HasProperty("_MetallicGlossMap")){v.SetTexture("_MetallicGlossMap",null);v.DisableKeyword("_METALLICGLOSSMAP");} if(v.HasProperty("_Metallic"))v.SetFloat("_Metallic",.12f); }
  EditorUtility.SetDirty(v);Materials[m]=v;return v;
 }
 static Material WarmGold(){
  var path=Root+"/Variants/Chill_ChampagneGold.mat";
  var v=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(v)return v;
  var shader=Shader.Find("Standard");if(!shader)throw new Exception("Built-in Standard shader missing.");
  v=new Material(shader);
  v.color=new Color(.79f,.52f,.19f,1);
  v.SetFloat("_Metallic",.12f);v.SetFloat("_Glossiness",.39f);
  v.EnableKeyword("_EMISSION");v.SetColor("_EmissionColor",new Color(.13f,.064f,.015f));
  AssetDatabase.CreateAsset(v,path);return v;
 }
 static Bounds B(GameObject g) {
  var rs=g.GetComponentsInChildren<Renderer>(); if(rs.Length==0)throw new Exception("No renderers "+g.name);
  Bounds b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;
 }
 static GameObject Place(Scene scene,Transform parent,string asset,Vector3 target,float maxH,float maxW,float yaw,bool floor=true,Material leaves=null) {
  var g=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>("t:Prefab",asset+".prefab"),scene);
  g.transform.SetParent(parent,true);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0f,yaw,0f));
  foreach(var r in g.GetComponentsInChildren<Renderer>()){
   r.sharedMaterials=r.sharedMaterials.Select(x=>asset.Contains("Star")?WarmGold():x?Finish(leaves&&x.name=="CP_Tree_Leaves"?leaves:x):x).ToArray();
  }
  foreach(var col in g.GetComponentsInChildren<Collider>(true)) col.enabled=false;
  var b=B(g);float s=Mathf.Min(maxH/Mathf.Max(.001f,b.size.y),maxW/Mathf.Max(.001f,Mathf.Max(b.size.x,b.size.z)));
  g.transform.localScale*=s;b=B(g);g.transform.position+=target-(floor?new Vector3(b.center.x,b.min.y,b.center.z):b.center);
  return g;
 }
 [MenuItem("Gaen/Seasonal/Build Christmas Preview")]
 public static void Build(){
  var source=SceneManager.GetActiveScene();
  if(!source.isDirty && EditorSceneManager.sceneCount==1 && source.path.StartsWith(Root+"/ChillRoom Christmas Preview",StringComparison.Ordinal)) source=EditorSceneManager.OpenScene(Src,OpenSceneMode.Single);
  if(!source.isLoaded || source.path!=Src || source.isDirty || EditorSceneManager.sceneCount!=1)throw new Exception("Open only the saved baseline scene; no unsaved work is overwritten.");
  if(System.IO.File.Exists(Preview))throw new Exception("Preview already exists; refusing overwrite.");
  if(!AssetDatabase.IsValidFolder(Root+"/Variants"))AssetDatabase.CreateFolder(Root,"Variants");
  Textures.Clear();Materials.Clear();
  if(!EditorSceneManager.SaveScene(source,Preview,true))throw new Exception("Could not copy the baseline.");
  var stage=EditorSceneManager.OpenScene(Preview,OpenSceneMode.Single);
  var group=new GameObject("Seasonal Christmas - Preview");var root=group.transform;
  Transform Zone(string name){var z=new GameObject(name).transform;z.SetParent(root,false);return z;}
  var entry=Zone("01 Entrance - tree, baubles and presents");
  var living=Zone("02 Living room - wreaths and stars");
  var cinema=Zone("03 Cinema - wreath and stars");
  var lit=Asset<Material>("t:Material","CP_Tree_Leaves_Lights.mat");
  var tree=Place(stage,entry,"CP_Tree",new Vector3(5.34f,.105f,2.82f),1.78f,1.15f,0,true,lit);
  // A slightly slimmer silhouette preserves the open sightline to the three QR posters.
  var t=tree.transform;var ts=t.localScale;t.localScale=new Vector3(ts.x*.77f,ts.y,ts.z*.77f);
  var b=B(tree);
  var deco=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>("t:Prefab","CP_Tree_Deco_Balls.prefab"),stage);
  deco.transform.SetParent(tree.transform,false);deco.transform.localPosition=Vector3.zero;
  foreach(var r in deco.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(x=>x?Finish(x):x).ToArray();
  foreach(var col in deco.GetComponentsInChildren<Collider>(true))col.enabled=false;
  Place(stage,entry,"CP_Tree_Deco_Top_Star_1",new Vector3(b.center.x,b.max.y-.02f,b.center.z),.20f,.22f,90);
  Place(stage,entry,"CP_Present_Large_1",new Vector3(5.42f,.105f,2.47f),.26f,.30f,17);
  Place(stage,entry,"CP_Present_Small_2",new Vector3(4.97f,.105f,2.69f),.21f,.25f,-12);
  Place(stage,entry,"CP_Present_Large_1",new Vector3(5.11f,.105f,3.10f),.17f,.23f,27);
  Place(stage,entry,"CP_Present_Small_2",new Vector3(5.51f,.105f,3.15f),.14f,.19f,-15);
  Place(stage,living,"CP_Wreath_1",new Vector3(2.76f,2.38f,6.02f),.51f,.51f,180,false);
  Place(stage,living,"CP_Deco_Star_Large_1",new Vector3(2.20f,2.47f,6.01f),.26f,.26f,180,false);
  Place(stage,living,"CP_Deco_Star_1_1",new Vector3(3.25f,2.33f,6.01f),.19f,.19f,180,false);
  Place(stage,living,"CP_Deco_Star_1_1",new Vector3(1.77f,2.38f,6.01f),.15f,.15f,180,false);
  Place(stage,cinema,"CP_Wreath_2",new Vector3(4.23f,5.89f,-3.45f),.47f,.47f,0,false);
  Place(stage,cinema,"CP_Deco_Star_Large_1",new Vector3(4.65f,5.85f,-3.45f),.28f,.28f,0,false);
  Place(stage,cinema,"CP_Deco_Star_1_1",new Vector3(4.93f,5.80f,-3.45f),.19f,.19f,0,false);
  foreach(Transform zone in root)foreach(Transform prop in zone)Debug.Log("CHRISTMAS_PREVIEW "+prop.name+" "+B(prop.gameObject));
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(stage);
  if(!EditorSceneManager.SaveScene(stage))throw new Exception("Could not save preview");
  Selection.activeGameObject=tree;var sceneView=SceneView.lastActiveSceneView;if(sceneView)sceneView.LookAt(b.center,Quaternion.LookRotation(new Vector3(1,-.12f,.22f)),2.1f,false,true);
  Debug.Log("CHRISTMAS_PREVIEW_SAVED "+stage.path);
  Capture("Christmas-entrance.png",new Vector3(1.83f,1.55f,3.30f),new Vector3(5.75f,1.32f,3.80f),56f);
  Capture("Christmas-cinema.png",new Vector3(4.40f,5.60f,-.75f),new Vector3(4.20f,5.75f,-3.55f),51f);
  Capture("Christmas-living.png",new Vector3(2.65f,1.62f,3.54f),new Vector3(2.78f,2.1f,6.03f),57f);
 }
 static void Capture(string name,Vector3 eye,Vector3 target,float fov){
  const int w=1120,h=760;
  var go=new GameObject("Seasonal temporary review camera",typeof(Camera));
  go.hideFlags=HideFlags.HideAndDontSave;
  var cam=go.GetComponent<Camera>();cam.enabled=false;
  go.transform.position=eye;go.transform.rotation=Quaternion.LookRotation(target-eye);
  cam.fieldOfView=fov;cam.nearClipPlane=.05f;cam.farClipPlane=80;
  var rt=new RenderTexture(w,h,24);var image=new Texture2D(w,h,TextureFormat.RGB24,false);
  var was=RenderTexture.active;
  try{
   cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
   image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
   System.IO.Directory.CreateDirectory("SeasonalPreviewOutput");
   System.IO.File.WriteAllBytes(System.IO.Path.Combine("SeasonalPreviewOutput",name),image.EncodeToPNG());
  }finally{RenderTexture.active=was;cam.targetTexture=null;UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
 
 }
}