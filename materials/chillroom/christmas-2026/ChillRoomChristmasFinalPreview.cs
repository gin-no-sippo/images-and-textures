using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class ChillRoomChristmasFinalPreview {
 const string Src="Assets/Gaen/JPIntegrated/ChillRoom Doppel Quality Safe Active Release.unity";
 const string Root="Assets/Gaen/SeasonalChristmas";
 const string Preview=Root+"/ChillRoom Christmas Preview V11.unity";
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
  var dest=Root+"/VariantsV11/Filtered_"+System.IO.Path.GetFileName(input);
  if(!AssetDatabase.LoadAssetAtPath<Texture2D>(dest)&&!AssetDatabase.CopyAsset(input,dest))throw new Exception("Copy failed: "+input);
  var imp=(TextureImporter)AssetImporter.GetAtPath(dest);
  var mipAlpha=imp.alphaSource!=TextureImporterAlphaSource.None && raw.name.IndexOf("Leaves",StringComparison.OrdinalIgnoreCase)>=0 && raw.name.IndexOf("Emiss",StringComparison.OrdinalIgnoreCase)<0;
  imp.maxTextureSize=256;imp.mipmapEnabled=true; imp.mipMapsPreserveCoverage=mipAlpha; if(mipAlpha)imp.alphaTestReferenceValue=.5f;
  imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=2;imp.textureCompression=TextureImporterCompression.CompressedHQ;
  imp.SaveAndReimport();v=AssetDatabase.LoadAssetAtPath<Texture2D>(dest);Textures[raw]=v;return v;
 }
 static Material Finish(Material m) {
  Material v;if(Materials.TryGetValue(m,out v))return v;
  var path=Root+"/VariantsV11/Chill_"+m.name+".mat";
  v=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!v){v=new Material(m); AssetDatabase.CreateAsset(v,path);}
  foreach(var prop in m.GetTexturePropertyNames()) if(m.GetTexture(prop) is Texture2D t) v.SetTexture(prop,TextureVariant(t));
  if(v.HasProperty("_EmissionMap")&&v.GetTexture("_EmissionMap")&&v.HasProperty("_EmissionColor"))
   v.SetColor("_EmissionColor",new Color(.85f,.67f,.43f,1f));
  if(v.HasProperty("_Glossiness")&&m.name=="CP_Props") { v.SetFloat("_Glossiness",.30f); if(v.HasProperty("_MetallicGlossMap")){v.SetTexture("_MetallicGlossMap",null);v.DisableKeyword("_METALLICGLOSSMAP");} if(v.HasProperty("_Metallic"))v.SetFloat("_Metallic",.12f); }
  EditorUtility.SetDirty(v);Materials[m]=v;return v;
 }
 static Material WarmGold(){
  var path=Root+"/VariantsV11/Chill_ChampagneGold.mat";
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
 [MenuItem("Gaen/Seasonal/Build Christmas Final Preview")]
 public static void Build(){
  var source=SceneManager.GetActiveScene();
  if(!source.isDirty && EditorSceneManager.sceneCount==1 && source.path.StartsWith(Root+"/ChillRoom Christmas Preview",StringComparison.Ordinal)) source=EditorSceneManager.OpenScene(Src,OpenSceneMode.Single);
  if(!source.isLoaded || source.path!=Src || source.isDirty || EditorSceneManager.sceneCount!=1)throw new Exception("Open only the saved baseline scene; no unsaved work is overwritten.");
  if(System.IO.File.Exists(Preview))throw new Exception("Preview already exists; refusing overwrite.");
  if(!AssetDatabase.IsValidFolder(Root+"/VariantsV11"))AssetDatabase.CreateFolder(Root,"VariantsV11");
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
  // The poster face is x=6.13, and Canvas_Painting_01 faces inward at z=6.15.
  var tree=Place(stage,entry,"CP_Tree",new Vector3(5.435f,.105f,5.465f),2.025f,1.36f,0,true,lit);
  var b=B(tree);
  var deco=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>("t:Prefab","CP_Tree_Deco_Balls.prefab"),stage);
  deco.transform.SetParent(tree.transform,false);deco.transform.localPosition=Vector3.zero;
  foreach(var r in deco.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(x=>x?Finish(x):x).ToArray();
  foreach(var col in deco.GetComponentsInChildren<Collider>(true))col.enabled=false;
  Place(stage,entry,"CP_Tree_Deco_Top_Star_1",new Vector3(b.center.x,b.max.y-.018f,b.center.z),.23f,.25f,56);
  Place(stage,entry,"CP_Present_Large_1",new Vector3(5.24f,.105f,5.08f),.27f,.31f,17);
  Place(stage,entry,"CP_Present_Small_2",new Vector3(4.96f,.105f,5.25f),.19f,.24f,-12);
  Place(stage,entry,"CP_Present_Large_1",new Vector3(5.63f,.105f,5.14f),.18f,.23f,27);
  // 1F: one restrained swag on the blank band; keep the picture and door untouched.
  Garland(living,new Vector3(1.70f,3.51f,6.084f),new Vector3(3.45f,3.51f,6.084f),"Living door wall swag");
  Mount(stage,living,"CP_Deco_Star_Large_1",new Vector3(2.57f,3.29f,6.15f),Vector3.back,.19f,180);
  Hang(living,new Vector3(1.30f,3.62f,4.92f),.28f,.13f,new Color(.75f,.10f,.12f),"Living cranberry");
  Hang(living,new Vector3(1.64f,3.62f,4.75f),.43f,.16f,new Color(.94f,.66f,.31f),"Living champagne");
  Hang(living,new Vector3(1.93f,3.62f,4.93f),.31f,.11f,new Color(.31f,.72f,.52f),"Living pine");
  // 2F: use solid wall bays; no props over existing controls, screens or loudspeakers.
  Mount(stage,cinema,"CP_Wreath_2",new Vector3(6.15f,6.45f,.27f),Vector3.left,.66f,90);
  Mount(stage,cinema,"CP_Deco_Star_1_1",new Vector3(6.15f,6.49f,-.24f),Vector3.left,.18f,90);
  Mount(stage,cinema,"CP_Deco_Star_Large_1",new Vector3(6.15f,6.57f,.81f),Vector3.left,.27f,90);
  Garland(cinema,new Vector3(6.083f,6.96f,-.63f),new Vector3(6.083f,6.96f,1.16f),"East wall festive swag");
  Mount(stage,cinema,"CP_Wreath_2",new Vector3(1.10f,6.48f,8.65f),Vector3.back,.60f,180);
  Garland(cinema,new Vector3(.10f,6.98f,8.58f),new Vector3(2.10f,6.98f,8.58f),"North rear wall festive swag");
  Mount(stage,cinema,"CP_Deco_Star_1_1",new Vector3(.60f,6.52f,8.65f),Vector3.back,.20f,180);
  Mount(stage,cinema,"CP_Deco_Star_1_1",new Vector3(1.60f,6.52f,8.65f),Vector3.back,.20f,180);
  Hang(cinema,new Vector3(4.58f,9.00f,1.07f),.68f,.22f,new Color(.75f,.10f,.12f),"Cinema cranberry");
  Hang(cinema,new Vector3(4.94f,9.00f,.68f),.94f,.26f,new Color(.94f,.66f,.31f),"Cinema champagne");
  Hang(cinema,new Vector3(5.36f,9.00f,.94f),.55f,.18f,new Color(.31f,.72f,.52f),"Cinema pine");
  // 3F: decorate perimeter, not the open walking/party area, glass doors or control panels.
  Garland(roof,new Vector3(6.12f,10.41f,-.519f),new Vector3(6.12f,10.41f,3.133f),"Terrace east rail swags");
  Mount(stage,roof,"CP_Wreath_2",new Vector3(6.13f,10.18f,1.307f),Vector3.left,.43f,90);
  Garland(roof,new Vector3(-.25f,10.40f,8.59f),new Vector3(3.56f,10.40f,8.59f),"Terrace north rail swags");
  Mount(stage,roof,"CP_Wreath_2",new Vector3(1.65f,10.14f,8.65f),Vector3.back,.45f,180);
  Mount(stage,roof,"CP_Deco_Star_1_1",new Vector3(.15f,10.31f,8.65f),Vector3.back,.18f,180);
  Mount(stage,roof,"CP_Deco_Star_Large_1",new Vector3(3.13f,10.31f,8.65f),Vector3.back,.23f,180);
  Place(stage,roof,"CP_Present_Large_1",new Vector3(5.76f,9.24f,8.15f),.40f,.45f,-12);
  Place(stage,roof,"CP_Present_Small_2",new Vector3(5.78f,9.24f,7.76f),.23f,.25f,16);
  Place(stage,roof,"CP_Present_Small_2",new Vector3(5.39f,9.24f,8.29f),.27f,.31f,-30);
  Flake(living,new Vector3(2.19f,3.62f,4.76f),.36f,.18f,0,"Living snowflake");
  Flake(cinema,new Vector3(4.36f,9.04f,1.81f),1.12f,.32f,90,"Lounge hanging snowflake");
  Flake(cinema,new Vector3(5.25f,9.04f,-.12f),.88f,.24f,90,"Lounge hanging small snowflake");
  Flake(cinema,new Vector3(2.58f,6.39f,8.61f),0,.34f,180,"Rear wall snowflake");
  Flake(cinema,new Vector3(2.96f,6.77f,8.61f),0,.23f,180,"Rear wall snowflake accent");
  Hang(roof,new Vector3(3.04f,12.83f,-3.37f),.58f,.23f,new Color(.75f,.10f,.12f),"Terrace lounge cranberry");
  Hang(roof,new Vector3(3.54f,12.83f,-3.52f),.77f,.28f,new Color(.94f,.66f,.31f),"Terrace lounge champagne");
  Hang(roof,new Vector3(3.99f,12.83f,-3.37f),.47f,.19f,new Color(.31f,.72f,.52f),"Terrace lounge pine");
  Flake(roof,new Vector3(4.43f,12.83f,-3.58f),.89f,.33f,180,"Terrace lounge snowflake");
  // Visible fasteners from below the top railing to the swags.
  foreach(float x in new[]{.00f,1.65f,3.32f}) Pin(roof,new Vector3(x,10.79f,8.65f),new Vector3(x,10.39f,8.59f),.008f);
  foreach(float z in new[]{-.495f,1.30f,3.10f}) Pin(roof,new Vector3(6.15f,10.79f,z),new Vector3(6.12f,10.40f,z),.008f);
  Lantern(roof,new Vector3(5.34f,9.24f,7.86f),1f);
  Lantern(roof,new Vector3(5.31f,9.24f,8.54f),.78f);
  Debug.Log("CHRISTMAS_V11_TREE wall-clear="+(6.15f-b.max.x)+","+(6.15f-b.max.z));
  foreach(Transform zone in root)foreach(Transform prop in zone)Debug.Log("CHRISTMAS_PREVIEW "+prop.name+" "+B(prop.gameObject));
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(stage);
  if(!EditorSceneManager.SaveScene(stage))throw new Exception("Could not save preview");
  Selection.activeGameObject=tree;var sceneView=SceneView.lastActiveSceneView;if(sceneView)sceneView.LookAt(b.center,Quaternion.LookRotation(new Vector3(1,-.12f,.22f)),2.1f,false,true);
  Debug.Log("CHRISTMAS_PREVIEW_SAVED "+stage.path);
  Capture("V11-entrance.png",new Vector3(2.82f,1.61f,4.08f),new Vector3(5.97f,1.43f,4.99f),66f);
  Capture("V11-entrance-posters.png",new Vector3(4.73f,1.64f,2.46f),new Vector3(6.13f,1.77f,4.43f),63f);
  Capture("V11-cinema-east.png",new Vector3(1.63f,6.07f,.20f),new Vector3(6.00f,7.24f,.24f),65f);
  Capture("V11-cinema-north.png",new Vector3(1.44f,5.90f,5.16f),new Vector3(1.10f,6.44f,8.65f),61f);
  Capture("V11-living.png",new Vector3(2.20f,1.65f,3.19f),new Vector3(2.45f,2.88f,6.03f),65f);
  Capture("V11-rooftop.png",new Vector3(.84f,10.95f,5.20f),new Vector3(3.34f,10.10f,8.53f),64f);
  Capture("V11-rooftop-lounge.png",new Vector3(3.30f,10.80f,-6.99f),new Vector3(3.53f,11.83f,-3.50f),55f);
 }
 static GameObject Mount(Scene scene,Transform parent,string asset,Vector3 surface,Vector3 inward,float size,float yaw){
  var g=Place(scene,parent,asset,surface,size,size,yaw,false);
  var box=B(g);
  float shell=Vector3.Dot(box.extents,new Vector3(Mathf.Abs(inward.x),0,Mathf.Abs(inward.z)));
  g.transform.position+=inward*(shell+.008f);
  return g;
 }
 static void Pin(Transform parent,Vector3 a,Vector3 b,float diameter){
  var c=GameObject.CreatePrimitive(PrimitiveType.Cylinder);c.name="Decor attachment";
  c.transform.SetParent(parent,false);c.transform.position=(a+b)*.5f;
  c.transform.rotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
  c.transform.localScale=new Vector3(diameter,(b-a).magnitude*.5f,diameter);
  UnityEngine.Object.DestroyImmediate(c.GetComponent<Collider>());c.GetComponent<Renderer>().sharedMaterial=WarmGold();
 }
 static Material SolidAccent(string name,Color color,float emission){
  var file=Root+"/VariantsV11/"+name+".mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(file);if(m)return m;
  m=new Material(Shader.Find("Standard"));m.color=color;m.SetFloat("_Glossiness",.24f);
  m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*emission);
  AssetDatabase.CreateAsset(m,file);return m;
 }
 static void Lantern(Transform parent,Vector3 basePos,float scale){
  var anchor=new GameObject("Original warm lantern").transform;anchor.SetParent(parent,false);
  anchor.position=basePos;anchor.localScale=Vector3.one*scale;
  var glass=SolidAccent("LanternAmber",new Color(1f,.61f,.21f),.66f);
  var frame=SolidAccent("LanternUmber",new Color(.15f,.10f,.063f),.07f);
  void Box(string name,Vector3 position,Vector3 size,Material material){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(anchor,false);
   go.transform.localPosition=position;go.transform.localScale=size;
   UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;
  }
  Box("Amber panes",new Vector3(0,.15f,0),new Vector3(.13f,.21f,.13f),glass);
  Box("Lantern plinth",new Vector3(0,.029f,0),new Vector3(.195f,.058f,.195f),frame);
  Box("Lantern rim",new Vector3(0,.255f,0),new Vector3(.195f,.048f,.195f),frame);
  Box("Lantern finial",new Vector3(0,.294f,0),new Vector3(.055f,.038f,.055f),frame);
  foreach(var x in new[]{-.067f,.067f})foreach(var z in new[]{-.067f,.067f})
   Box("Lantern jamb",new Vector3(x,.14f,z),new Vector3(.018f,.24f,.018f),frame);
 }
 static void Flake(Transform parent,Vector3 attachment,float drop,float diameter,float yaw,string label){
  var meshPath=Root+"/VariantsV11/OriginalCutSnowflake.asset";
  var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
  if(!mesh){
   mesh=new Mesh{name="Gaen cut paper snowflake"};var vv=new List<Vector3>();var tt=new List<int>();
   void Cut(Vector3 a,Vector3 b,float width){
    Vector3 off=Vector3.Cross(Vector3.forward,(b-a).normalized)*width*.5f;int j=vv.Count;
    vv.AddRange(new[]{a-off,b-off,b+off,a+off});tt.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
    var back=Vector3.forward*.012f;
    vv.AddRange(new[]{a-off-back,b-off-back,b+off-back,a+off-back});
    tt.AddRange(new[]{j+4,j+6,j+5,j+4,j+7,j+6});
   }
   for(int i=0;i<6;i++){
    var d=Quaternion.AngleAxis(60*i,Vector3.forward)*Vector3.up;
    Cut(Vector3.zero,d*.5f,.051f);
    foreach(float side in new[]{-1f,1f}){
     var u=Quaternion.AngleAxis(52f*side,Vector3.forward)*d;
     Cut(d*.22f,d*.22f+u*.16f,.038f);Cut(d*.34f,d*.34f+u*.13f,.033f);
    }
   }
   mesh.SetVertices(vv);mesh.SetTriangles(tt,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,meshPath);
  }
  var pos=attachment-Vector3.up*drop;
  if(drop>0)Pin(parent,attachment,pos+Vector3.up*diameter*.50f,.0028f);
  var g=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);
  g.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));g.transform.localScale=Vector3.one*diameter;
  g.GetComponent<MeshFilter>().sharedMesh=mesh;
  g.GetComponent<MeshRenderer>().sharedMaterial=SolidAccent("SnowflakeIvory",new Color(.94f,.86f,.68f),.35f);
 }
 static void Hang(Transform parent,Vector3 attachment,float drop,float diameter,Color color,string label){
  var anchor=new GameObject(label).transform;anchor.SetParent(parent,false);anchor.position=attachment;
  var plate=GameObject.CreatePrimitive(PrimitiveType.Cylinder);plate.name="Ceiling rosette";
  plate.transform.SetParent(anchor,false);plate.transform.localScale=new Vector3(.025f,.009f,.025f);
  UnityEngine.Object.DestroyImmediate(plate.GetComponent<Collider>());plate.GetComponent<Renderer>().sharedMaterial=WarmGold();
  var stem=GameObject.CreatePrimitive(PrimitiveType.Cylinder);stem.name="Hanging cord";
  stem.transform.SetParent(anchor,false);
  stem.transform.localPosition=Vector3.down*drop*.5f;stem.transform.localScale=new Vector3(.0022f,drop*.5f,.0022f);
  UnityEngine.Object.DestroyImmediate(stem.GetComponent<Collider>());stem.GetComponent<Renderer>().sharedMaterial=WarmGold();
  var cap=GameObject.CreatePrimitive(PrimitiveType.Cylinder);cap.name="Champagne cap";
  cap.transform.SetParent(anchor,false); cap.transform.localPosition=Vector3.down*drop;
  cap.transform.localScale=new Vector3(diameter*.20f,diameter*.06f,diameter*.20f);
  UnityEngine.Object.DestroyImmediate(cap.GetComponent<Collider>());cap.GetComponent<Renderer>().sharedMaterial=WarmGold();
  var ball=new GameObject("Striped glass bauble",typeof(MeshFilter),typeof(MeshRenderer));
  ball.transform.SetParent(anchor,false); ball.transform.localPosition=Vector3.down*(drop+diameter*.50f);
  ball.transform.localScale=Vector3.one*diameter;
  var geometry=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/VariantsV11/BaubleGeo.asset");
  if(!geometry){
   geometry=new Mesh{name="Gaen lightweight UV bauble"}; var v=new List<Vector3>();var uv=new List<Vector2>();var n=new List<Vector3>();var tris=new List<int>();
   const int rings=10, meridians=20;
   for(int a=0;a<=rings;a++)for(int b=0;b<=meridians;b++){
    float theta=Mathf.PI*a/rings, phi=2*Mathf.PI*b/meridians;
    var normal=new Vector3(Mathf.Sin(theta)*Mathf.Cos(phi),Mathf.Cos(theta),Mathf.Sin(theta)*Mathf.Sin(phi));
    v.Add(normal*.5f);n.Add(normal);uv.Add(new Vector2((float)b/meridians,1f-(float)a/rings));
    if(a<rings&&b<meridians){int j=a*(meridians+1)+b,k=j+meridians+1;if(a!=0)tris.AddRange(new[]{j,j+1,k});if(a!=rings-1)tris.AddRange(new[]{j+1,k+1,k});}
   }
   geometry.SetVertices(v);geometry.SetNormals(n);geometry.SetUVs(0,uv);geometry.SetTriangles(tris,0);geometry.RecalculateBounds();
   AssetDatabase.CreateAsset(geometry,Root+"/VariantsV11/BaubleGeo.asset");
  }
  ball.GetComponent<MeshFilter>().sharedMesh=geometry;
  var suffix=ColorUtility.ToHtmlStringRGB(color);
  var path=Root+"/VariantsV11/Bauble_"+suffix+".mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){
   var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Original/gaen-bauble-ribbon.png");
   if(!tex)throw new Exception("Owned original ribbon texture not imported.");
   m=new Material(Shader.Find("Standard"));m.mainTexture=tex;m.color=color;m.SetFloat("_Glossiness",.56f);m.SetFloat("_Metallic",.23f);
   m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.10f);AssetDatabase.CreateAsset(m,path);
  }
  ball.GetComponent<MeshRenderer>().sharedMaterial=m;
 }
 static Material GarlandGreen(){
  var path=Root+"/VariantsV11/Chill_GarlandPine.mat";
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
   var file=Root+"/VariantsV11/V11_"+label.Replace(' ','_')+"_"+name.Replace(' ','_')+".asset";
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
