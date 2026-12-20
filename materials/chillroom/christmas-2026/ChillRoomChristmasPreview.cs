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
 const string Preview=Root+"/ChillRoom Christmas Preview V8.unity";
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
  var roof=Zone("04 Rooftop - wreath and rail garland");
  var lit=Asset<Material>("t:Material","CP_Tree_Leaves_Lights.mat");
  var tree=Place(stage,entry,"CP_Tree",new Vector3(5.21f,.105f,2.77f),1.78f,1.15f,0,true,lit);
  // Apply uniform scale to preserve branch/trunk proportions. The layout, not stretching, handles QR clearance.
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
  Place(stage,living,"CP_Wreath_1",new Vector3(2.76f,3.23f,5.98f),.51f,.51f,180,false);
  Place(stage,living,"CP_Deco_Star_Large_1",new Vector3(2.20f,3.26f,5.97f),.26f,.26f,180,false);
  Place(stage,living,"CP_Deco_Star_1_1",new Vector3(3.25f,3.19f,5.97f),.19f,.19f,180,false);
  Place(stage,living,"CP_Deco_Star_1_1",new Vector3(1.77f,3.19f,5.97f),.15f,.15f,180,false);
  Place(stage,cinema,"CP_Wreath_2",new Vector3(.35f,6.32f,-3.55f),.47f,.47f,0,false);
  Place(stage,cinema,"CP_Deco_Star_Large_1",new Vector3(-.02f,6.44f,-3.55f),.28f,.28f,0,false);
  Place(stage,cinema,"CP_Deco_Star_1_1",new Vector3(.76f,6.39f,-3.55f),.19f,.19f,0,false);
  Place(stage,roof,"CP_Wreath_1",new Vector3(2.58f,10.81f,-2.35f),.45f,.45f,180,false);
  Garland(roof,new Vector3(6.12f,10.42f,-.519f),new Vector3(6.12f,10.42f,3.133f),"Terrace rail swags");
  Place(stage,roof,"CP_Deco_Star_1_1",new Vector3(6.08f,10.40f,-.519f),.15f,.15f,90,false);
  Place(stage,roof,"CP_Deco_Star_1_1",new Vector3(6.08f,10.40f,3.133f),.15f,.15f,90,false);
  Place(stage,roof,"CP_Wreath_2",new Vector3(6.07f,10.17f,1.307f),.42f,.42f,90,false);
  Garland(living,new Vector3(1.45f,3.51f,5.97f),new Vector3(3.63f,3.51f,5.97f),"Living room swag");
  Garland(cinema,new Vector3(-.53f,6.70f,-3.55f),new Vector3(1.19f,6.70f,-3.55f),"Cinema doorway swag");
  foreach(Transform zone in root)foreach(Transform prop in zone)Debug.Log("CHRISTMAS_PREVIEW "+prop.name+" "+B(prop.gameObject));
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(stage);
  if(!EditorSceneManager.SaveScene(stage))throw new Exception("Could not save preview");
  Selection.activeGameObject=tree;var sceneView=SceneView.lastActiveSceneView;if(sceneView)sceneView.LookAt(b.center,Quaternion.LookRotation(new Vector3(1,-.12f,.22f)),2.1f,false,true);
  Debug.Log("CHRISTMAS_PREVIEW_SAVED "+stage.path);
  Capture("Christmas-entrance.png",new Vector3(1.83f,1.55f,3.30f),new Vector3(5.75f,1.32f,3.80f),56f);
  Capture("Christmas-cinema.png",new Vector3(1.02f,5.65f,-.45f),new Vector3(.50f,6.18f,-3.58f),52f);
  Capture("Christmas-living.png",new Vector3(2.65f,1.65f,3.06f),new Vector3(2.65f,2.91f,6.03f),59f);
  Capture("Christmas-rooftop.png",new Vector3(3.28f,10.87f,2.90f),new Vector3(6.16f,10.23f,1.35f),56f);
 }
 static Material GarlandGreen(){
  var path=Root+"/Variants/Chill_GarlandPine.mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
  m=new Material(Shader.Find("Standard"));m.color=new Color(.055f,.22f,.108f);m.SetFloat("_Glossiness",.16f);
  AssetDatabase.CreateAsset(m,path);return m;
 }
 static void Garland(Transform root,Vector3 a,Vector3 b,string label){
  var group=new GameObject(label);group.transform.SetParent(root,false);group.transform.position=a;
  var dir=(b-a).normalized;var side=Vector3.Cross(dir,Vector3.up).normalized;
  const int count=24, sides=6; var verts=new List<Vector3>();var triangles=new List<int>();
  var goldVerts=new List<Vector3>();var goldTris=new List<int>();
  Vector3 Cord(float u)=>Vector3.Lerp(Vector3.zero,b-a,u)-Vector3.up*(.15f*Mathf.Sin(2f*Mathf.PI*u)*Mathf.Sin(2f*Mathf.PI*u));
  for(var i=0;i<=count;i++){
   float u=(float)i/count;var pos=Cord(u);
   for(var k=0;k<sides;k++){
    float arc=k*2f*Mathf.PI/sides;
    float radius=.031f+.006f*Mathf.Sin(i*1.63f+k*2.7f);
    verts.Add(pos+(Mathf.Cos(arc)*side+Mathf.Sin(arc)*Vector3.up)*radius);
    if(i<count){var x=i*sides+k;var y=i*sides+(k+1)%sides;triangles.AddRange(new[]{x,x+sides,y,y,x+sides,y+sides});}
   }
   if(i%3==1){
    Vector3 p=pos-Vector3.up*.032f;
    int j=goldVerts.Count;const float r=.021f;
    goldVerts.AddRange(new[]{p+Vector3.up*r,p-Vector3.up*r,p+side*r,p-side*r,p+dir*r,p-dir*r});
    foreach(var x in new[]{0,2,4,0,4,3,0,3,5,0,5,2,1,4,2,1,3,4,1,5,3,1,2,5})goldTris.Add(j+x);
   }
  }
  // Add jagged pine sprigs to the same mesh, double sided so the rail reads well from both sides.
  int sprigs=Mathf.Max(20,Mathf.RoundToInt((b-a).magnitude*16f));
  for(int i=0;i<=sprigs;i++){
   var u=(float)i/sprigs;var p=Cord(u);
   for(int k=0;k<3;k++){
    float angle=2.399963f*i+2.094395f*k;
    var outward=Mathf.Cos(angle)*side+Mathf.Sin(angle)*Vector3.up;
    var across=Vector3.Cross(dir,outward).normalized;
    var tip=p+outward*(.044f+.013f*Mathf.Sin(i*1.21f+k*4f))+dir*(k%2==0?.043f:-.041f);
    int j=verts.Count;
    verts.Add(p+dir*.013f);verts.Add(p+outward*.024f-across*.015f);verts.Add(tip);verts.Add(p+outward*.020f+across*.013f);
    triangles.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
    var n=Vector3.Cross(verts[j+1]-verts[j],verts[j+2]-verts[j]).normalized;
    for(int l=0;l<4;l++)verts.Add(verts[j+l]-n*.0007f);
    triangles.AddRange(new[]{j+6,j+5,j+4,j+7,j+6,j+4});
   }
  }
  AddMesh("Pine braid",verts,triangles,GarlandGreen());
  AddMesh("Warm gold beads",goldVerts,goldTris,WarmGold());
  void AddMesh(string name,List<Vector3> vv,List<int> tt,Material m){
   var file=Root+"/Variants/V8_"+label.Replace(' ','_')+"_"+name.Replace(' ','_')+".asset";
   var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(file);
   if(!mesh){mesh=new Mesh{name=label+" "+name};mesh.SetVertices(vv);mesh.SetTriangles(tt,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,file);}
   var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(group.transform,false);
   g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=m;
  }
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