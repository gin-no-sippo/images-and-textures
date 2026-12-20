using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class ChillRoomChristmasInteriorFinal {
 const string Src="Assets/Gaen/JPIntegrated/ChillRoom Doppel Quality Safe Active Release.unity";
 const string Root="Assets/Gaen/SeasonalChristmas";
 const string Preview=Root+"/ChillRoom Christmas Preview V15.unity";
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
  var dest=Root+"/VariantsV15/Filtered_"+System.IO.Path.GetFileNameWithoutExtension(input)+".png";
  if(!AssetDatabase.LoadAssetAtPath<Texture2D>(dest)){
   var rawImporter=AssetImporter.GetAtPath(input) as TextureImporter;
   var linear=rawImporter!=null && !rawImporter.sRGBTexture;
   var tex=new Texture2D(128,128,TextureFormat.RGBA32,false,linear);
   var target=RenderTexture.GetTemporary(128,128,0,RenderTextureFormat.ARGB32,linear?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB);
   var prev=RenderTexture.active;
   try{
    Graphics.Blit(raw,target);RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,128,128),0,0);tex.Apply();
    System.IO.File.WriteAllBytes(dest,tex.EncodeToPNG());
   }finally{RenderTexture.active=prev;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.DestroyImmediate(tex);}
   AssetDatabase.ImportAsset(dest,ImportAssetOptions.ForceSynchronousImport);
  }
  var imp=(TextureImporter)AssetImporter.GetAtPath(dest);
  var mipAlpha=imp.alphaSource!=TextureImporterAlphaSource.None && raw.name.IndexOf("Leaves",StringComparison.OrdinalIgnoreCase)>=0 && raw.name.IndexOf("Emiss",StringComparison.OrdinalIgnoreCase)<0;
  imp.maxTextureSize=128;imp.mipmapEnabled=true; imp.mipMapsPreserveCoverage=mipAlpha; if(mipAlpha)imp.alphaTestReferenceValue=.5f;
  imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=2;imp.textureCompression=TextureImporterCompression.CompressedHQ;
  imp.SaveAndReimport();v=AssetDatabase.LoadAssetAtPath<Texture2D>(dest);Textures[raw]=v;return v;
 }
 static Material Finish(Material m) {
  Material v;if(Materials.TryGetValue(m,out v))return v;
  var path=Root+"/VariantsV15/Chill_"+m.name+".mat";
  v=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!v){v=new Material(m); AssetDatabase.CreateAsset(v,path);}
  foreach(var prop in m.GetTexturePropertyNames()) if(m.GetTexture(prop) is Texture2D t) v.SetTexture(prop,TextureVariant(t));
  if(v.HasProperty("_EmissionMap")&&v.GetTexture("_EmissionMap")&&v.HasProperty("_EmissionColor"))
   v.SetColor("_EmissionColor",new Color(.85f,.67f,.43f,1f));
  if(v.HasProperty("_Glossiness")&&m.name=="CP_Props") { v.SetFloat("_Glossiness",.30f); if(v.HasProperty("_MetallicGlossMap")){v.SetTexture("_MetallicGlossMap",null);v.DisableKeyword("_METALLICGLOSSMAP");} if(v.HasProperty("_Metallic"))v.SetFloat("_Metallic",.12f); }
  EditorUtility.SetDirty(v);Materials[m]=v;return v;
 }
 static Material WarmGold(){
  var path=Root+"/VariantsV15/Chill_ChampagneGold.mat";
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
 [MenuItem("Gaen/Seasonal/Build Christmas Interior Final")]
 public static void Build(){
  var source=SceneManager.GetActiveScene();
  if(!source.isDirty && EditorSceneManager.sceneCount==1 && source.path.StartsWith(Root+"/ChillRoom Christmas Preview",StringComparison.Ordinal)) source=EditorSceneManager.OpenScene(Src,OpenSceneMode.Single);
  if(!source.isLoaded || source.path!=Src || source.isDirty || EditorSceneManager.sceneCount!=1)throw new Exception("Open only the saved baseline scene; no unsaved work is overwritten.");
  if(System.IO.File.Exists(Preview))throw new Exception("Preview already exists; refusing overwrite.");
  if(!AssetDatabase.IsValidFolder(Root+"/VariantsV15"))AssetDatabase.CreateFolder(Root,"VariantsV15");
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
  // Every block below is room-local. The balcony contains no seasonal objects.
  var kitchen=Zone("01 Kitchen and dining");
  var hall=Zone("01 Entrance hall and stair");
  var study=Zone("01 PC room and single bedroom");
  var bedroom=Zone("01 Double bedroom");
  var bath=Zone("01 Bathroom and laundry");
  var closet=Zone("01 Walk-in closet");
  var bar=Zone("01 Bar");
  var games=Zone("02 Entertainment games room");
  var seats=Zone("02 Theater seating");
  roof.name="03 Indoor gym and open space";
  Flake(living,new Vector3(2.19f,3.62f,4.76f),.36f,.18f,0,"Living snowflake");
  Hang(living,new Vector3(-.85f,3.64f,.86f),.59f,.21f,new Color(.92f,.67f,.36f),"Tatami gold");
  Hang(living,new Vector3(-.35f,3.64f,.88f),.43f,.16f,new Color(.74f,.12f,.14f),"Tatami cranberry");
  Flake(living,new Vector3(-.05f,3.64f,.94f),.55f,.24f,0,"Tatami paper snowflake");
  Hang(kitchen,new Vector3(-1.66f,3.75f,7.10f),.58f,.18f,new Color(.72f,.11f,.14f),"Kitchen cranberry");
  Flake(kitchen,new Vector3(-1.24f,3.75f,7.05f),.54f,.22f,180,"Kitchen cut paper snow");
  Hang(kitchen,new Vector3(-.82f,3.75f,7.09f),.36f,.16f,new Color(.94f,.68f,.36f),"Kitchen champagne");
  // Keep the worktop clear of appliances and cabinet doors.
  Flake(hall,new Vector3(6.102f,2.78f,-1.49f),0,.23f,90,"Hall upper snow");
  Mount(stage,hall,"CP_Deco_Star_Large_1",new Vector3(6.15f,2.48f,-1.51f),Vector3.left,.21f,90);
  Hang(hall,new Vector3(4.83f,3.77f,-2.56f),.38f,.16f,new Color(.94f,.67f,.30f),"Hall ribbon sphere");
  Place(stage,hall,"CP_Present_Small_2",new Vector3(5.78f,.105f,-2.97f),.24f,.28f,-10);
  Flake(study,new Vector3(-5.79f,3.71f,7.30f),.55f,.25f,180,"Desk snowflake");
  Hang(study,new Vector3(-6.25f,3.71f,7.35f),.51f,.17f,new Color(.72f,.12f,.14f),"Desk cranberry");
  Hang(study,new Vector3(-6.67f,3.71f,7.46f),.37f,.16f,new Color(.94f,.68f,.34f),"Desk champagne");
  Place(stage,study,"CP_Present_Small_2",new Vector3(-7.65f,.105f,8.07f),.27f,.28f,14);
  Flake(study,new Vector3(-7.82f,3.71f,5.40f),.48f,.27f,0,"Single bed snowflake");
  Hang(study,new Vector3(-7.41f,3.71f,5.46f),.47f,.19f,new Color(.82f,.18f,.20f),"Single bed ribbon sphere");
  Hang(study,new Vector3(-6.93f,3.71f,5.53f),.31f,.15f,new Color(.94f,.68f,.34f),"Single bed champagne");
  Mount(stage,bedroom,"CP_Wreath_2",new Vector3(-1.35f,2.48f,-10.27f),Vector3.left,.56f,90);
  Flake(bedroom,new Vector3(-1.402f,2.63f,-10.84f),0,.24f,90,"Bedroom snow accent");
  Flake(bedroom,new Vector3(-1.402f,2.54f,-9.72f),0,.20f,90,"Bedroom snow accent");
  Hang(bedroom,new Vector3(-4.65f,3.78f,-10.48f),.56f,.22f,new Color(.72f,.12f,.14f),"Double bed cranberry");
  Hang(bedroom,new Vector3(-4.11f,3.78f,-10.43f),.43f,.17f,new Color(.94f,.68f,.34f),"Double bed champagne");
  Flake(bedroom,new Vector3(-3.64f,3.78f,-10.52f),.58f,.27f,180,"Double bed paper snow");
  Place(stage,bedroom,"CP_Present_Small_2",new Vector3(-6.47f,.105f,-11.68f),.30f,.33f,12);
  Mount(stage,bath,"CP_Wreath_2",new Vector3(3.65f,2.72f,-9.40f),Vector3.left,.43f,90);
  Flake(bath,new Vector3(3.596f,2.78f,-10.04f),0,.22f,90,"Bath snow tile");
  Flake(bath,new Vector3(3.596f,2.83f,-8.92f),0,.18f,90,"Bath snow tile");
  Hang(bath,new Vector3(.63f,3.76f,-8.43f),.39f,.15f,new Color(.56f,.76f,.83f),"Laundry pale blue");
  Flake(bath,new Vector3(.89f,3.76f,-8.44f),.48f,.20f,0,"Laundry snowflake");
  Place(stage,closet,"CP_Present_Small_2",new Vector3(-.90f,1.323f,-6.87f),.17f,.18f,14);
  Stocking(closet,new Vector3(.13f,1.955f,-7.18f),.31f,0,"Ribbon stocking on closet rail");
  Stocking(closet,new Vector3(.58f,1.955f,-7.18f),.25f,0,"Short stocking on closet rail");
  Flake(closet,new Vector3(-.28f,1.965f,-7.19f),.22f,.20f,0,"Closet rail snowflake");
  Mount(stage,bar,"CP_Wreath_2",new Vector3(-8.40f,2.41f,-2.34f),Vector3.right,.56f,-90);
  Hang(bar,new Vector3(-6.51f,3.77f,-1.67f),.46f,.20f,new Color(.77f,.13f,.14f),"Bar mulled wine");
  Hang(bar,new Vector3(-6.53f,3.77f,-.99f),.60f,.24f,new Color(.95f,.69f,.35f),"Bar warm brass");
  Hang(bar,new Vector3(-6.49f,3.77f,-.34f),.46f,.17f,new Color(.32f,.73f,.55f),"Bar pine green");
  Flake(bar,new Vector3(-6.46f,3.77f,-2.07f),.45f,.24f,90,"Bar snow accent");
  Flake(cinema,new Vector3(4.36f,9.04f,1.81f),1.12f,.32f,90,"Lounge hanging snowflake");
  Flake(cinema,new Vector3(5.25f,9.04f,-.12f),.88f,.24f,90,"Lounge hanging small snowflake");
  Flake(cinema,new Vector3(2.58f,6.39f,8.61f),0,.34f,180,"Rear wall snowflake");
  Flake(cinema,new Vector3(2.96f,6.77f,8.61f),0,.23f,180,"Rear wall snowflake accent");
  var blocks=stage.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(false))
   .Where(r=>r.name=="Firm upholstered back frame" && r.bounds.center.y>4f && r.bounds.center.y<5.6f && r.bounds.center.z>1f && r.bounds.center.z<5.5f)
   .OrderBy(r=>r.bounds.center.z).ThenBy(r=>r.bounds.center.x).ToArray();
  if(blocks.Length!=4)throw new Exception("Expected four two-seat backs; got "+blocks.Length);
  foreach(var back in blocks){
   var bounds=back.bounds;
   foreach(float side in new[]{-.25f,.25f})
    Bow(seats,new Vector3(bounds.center.x+bounds.size.x*side,bounds.center.y+.06f,bounds.max.z+.009f),.31f);
  }
  Debug.Log("SEASONAL_V15 seat-back blocks="+blocks.Length+" decorated seats="+blocks.Length*2);
  // Aisle side accents are high or on fixed surfaces, not on seat sitting areas.
  Lantern(seats,new Vector3(-7.95f,4.13f,.35f),.74f);
  Lantern(seats,new Vector3(-7.95f,4.13f,3.58f),.74f);
  Hang(games,new Vector3(-6.22f,9.02f,-8.67f),1.02f,.26f,new Color(.76f,.12f,.17f),"Games red jewel");
  Flake(games,new Vector3(-5.65f,9.02f,-8.79f),1.25f,.36f,-30,"Games snow ornament");
  Hang(games,new Vector3(-5.11f,9.02f,-8.65f),.80f,.23f,new Color(.94f,.69f,.34f),"Games gold jewel");
  Hang(games,new Vector3(-4.60f,9.02f,-8.72f),1.09f,.20f,new Color(.33f,.72f,.56f),"Games pine jewel");
  Mount(stage,games,"CP_Wreath_2",new Vector3(-5.60f,6.99f,-13.304f),Vector3.forward,.58f,0);
  Flake(games,new Vector3(-6.21f,7.08f,-13.255f),0,.30f,0,"Games wall paper snow");
  Flake(games,new Vector3(-4.97f,7.04f,-13.255f),0,.25f,0,"Games wall paper snow");
  Lantern(games,new Vector3(-7.84f,4.13f,-10.36f),.96f);
  Place(stage,games,"CP_Present_Small_2",new Vector3(-8.02f,4.13f,-9.97f),.31f,.35f,14);
  // All 3F coordinates stay behind the facade at z = -2.43.
  foreach(var x in new[]{-5.0f,.10f,3.55f}){
   Hang(roof,new Vector3(x-.48f,12.83f,-3.72f),.62f,.24f,new Color(.79f,.13f,.19f),"Indoor cranberry "+x);
   Hang(roof,new Vector3(x,12.83f,-3.91f),.85f,.28f,new Color(.94f,.68f,.34f),"Indoor champagne "+x);
   Hang(roof,new Vector3(x+.43f,12.83f,-3.75f),.51f,.19f,new Color(.32f,.73f,.55f),"Indoor pine "+x);
   Flake(roof,new Vector3(x+.86f,12.83f,-3.82f),.93f,.32f,180,"Indoor hanging snow "+x);
  }
  Lantern(roof,new Vector3(5.70f,9.24f,-3.03f),1f);
  Place(stage,roof,"CP_Present_Small_2",new Vector3(5.38f,9.24f,-3.09f),.27f,.30f,12);
  Place(stage,roof,"CP_Present_Large_3",new Vector3(5.75f,9.24f,-3.44f),.37f,.42f,-17);
  Lantern(roof,new Vector3(-7.84f,9.24f,-4.12f),.87f);
  Place(stage,roof,"CP_Present_Small_2",new Vector3(-8.14f,9.24f,-4.40f),.26f,.29f,9);
  Stocking(bedroom,new Vector3(-1.42f,1.92f,-10.28f),.43f,270,"Double bedroom felt stocking");
  Stocking(study,new Vector3(-7.14f,2.86f,8.53f),.33f,180,"PC room felt stocking");
  Stocking(games,new Vector3(-5.80f,6.51f,-13.24f),.42f,0,"Games felt stocking");
  Stocking(games,new Vector3(-5.29f,5.93f,-13.24f),.36f,0,"Games small felt stocking");
  foreach(var obj in root.GetComponentsInChildren<Transform>(false).Where(o=>o.name=="Velvet seat ribbon"||o.name=="Original warm lantern").ToArray()) Condense(obj);
  var roofBounds=B(roof.gameObject);if(roofBounds.max.z>=-2.43f)throw new Exception("Seasonal content crosses the balcony boundary.");
  Debug.Log("SEASONAL_V15 balcony=empty by bounds; max z="+roofBounds.max.z+" zones="+root.childCount+" adornments="+root.GetComponentsInChildren<Renderer>().Length);
  Debug.Log("CHRISTMAS_V15_TREE wall-clear="+(6.15f-b.max.x)+","+(6.15f-b.max.z));
  foreach(Transform zone in root)foreach(Transform prop in zone)Debug.Log("CHRISTMAS_PREVIEW "+prop.name+" "+B(prop.gameObject));
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(stage);
  if(!EditorSceneManager.SaveScene(stage))throw new Exception("Could not save preview");
  Selection.activeGameObject=tree;var sceneView=SceneView.lastActiveSceneView;if(sceneView)sceneView.LookAt(b.center,Quaternion.LookRotation(new Vector3(1,-.12f,.22f)),2.1f,false,true);
  Debug.Log("CHRISTMAS_PREVIEW_SAVED "+stage.path);
  Capture("V15-01-entry.png",new Vector3(2.82f,1.61f,4.08f),new Vector3(5.97f,1.43f,4.99f),66f);
  Capture("V15-02-living.png",new Vector3(2.16f,1.66f,2.12f),new Vector3(-.60f,2.30f,.60f),68f);
  Capture("V15-03-kitchen.png",new Vector3(1.09f,1.67f,5.98f),new Vector3(-1.03f,2.24f,7.71f),67f);
  Capture("V15-04-study.png",new Vector3(-5.8f,1.67f,5.27f),new Vector3(-6.45f,2.31f,7.92f),70f);
  Capture("V15-05-bedroom.png",new Vector3(-4.55f,1.67f,-7.42f),new Vector3(-3.74f,2.18f,-11.28f),67f);
  Capture("V15-06-bath.png",new Vector3(.26f,1.66f,-7.90f),new Vector3(2.92f,2.29f,-10.29f),68f);
  Capture("V15-07-bar.png",new Vector3(-4.22f,1.68f,-1.36f),new Vector3(-7.43f,2.24f,-1.36f),65f);
  Capture("V15-08-theater.png",new Vector3(-3.60f,6.04f,6.65f),new Vector3(-3.68f,4.91f,1.57f),73f);
  Capture("V15-09-games.png",new Vector3(-3.54f,6.01f,-6.52f),new Vector3(-7.49f,6.52f,-9.62f),67f);
  Capture("V15-10-roof-indoor.png",new Vector3(1.23f,10.82f,-7.73f),new Vector3(1.1f,11.66f,-3.70f),76f);
  Capture("V15-11-balcony.png",new Vector3(.88f,11.08f,-1.52f),new Vector3(.82f,9.89f,5.53f),70f);
  Capture("V15-12-closet-hall.png",new Vector3(.18f,1.75f,-6.44f),new Vector3(.14f,1.80f,-7.19f),74f);
  Capture("V15-16-games-wall.png",new Vector3(-5.90f,6.14f,-10.30f),new Vector3(-5.60f,6.67f,-13.29f),71f);
  Capture("V15-14-single-bed.png",new Vector3(-5.51f,1.68f,7.18f),new Vector3(-7.34f,2.32f,5.60f),69f);
  Capture("V15-15-entrance-hall.png",new Vector3(4.06f,1.67f,-2.04f),new Vector3(6.05f,2.05f,-1.10f),72f);
  Capture("V15-13-cinema-wall.png",new Vector3(1.63f,6.07f,.20f),new Vector3(6.00f,7.24f,.24f),65f);
 }
 static void Condense(Transform anchor){
  var parts=anchor.GetComponentsInChildren<MeshFilter>(false).Where(f=>f.sharedMesh&&f.sharedMesh.isReadable&&f.GetComponent<MeshRenderer>()).ToArray();
  foreach(var set in parts.GroupBy(f=>f.GetComponent<MeshRenderer>().sharedMaterial)){
   var instances=set.ToArray();if(instances.Length<2)continue;
   var path=Root+"/VariantsV15/"+anchor.name.Replace(" ","_")+"_"+set.Key.name+".asset";
   var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   if(!mesh){
    var data=instances.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=anchor.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray();
    mesh=new Mesh{name=anchor.name+" "+set.Key.name};mesh.CombineMeshes(data,true,true,false);
    AssetDatabase.CreateAsset(mesh,path);
   }
   var g=new GameObject(set.Key.name+" combined",typeof(MeshFilter),typeof(MeshRenderer));
   g.transform.SetParent(anchor,false);g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=set.Key;
   foreach(var part in instances)UnityEngine.Object.DestroyImmediate(part.gameObject);
  }
 }
 static void Stocking(Transform parent,Vector3 hook,float size,float yaw,string label){
  var anchor=new GameObject(label).transform;anchor.SetParent(parent,false);
  anchor.SetPositionAndRotation(hook,Quaternion.Euler(0,yaw,0));anchor.localScale=Vector3.one*size;
  var scarlet=SolidAccent("StockingFelt",new Color(.77f,.105f,.14f),.25f);
  var cream=SolidAccent("StockingNaturalWool",new Color(.92f,.82f,.64f),.27f);
  void Surface(string name,Vector2[] points,Material mat){
   var path=Root+"/VariantsV15/"+name+".asset";
   var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   if(!mesh){
    var v=new List<Vector3>();var tr=new List<int>();
    Vector2 c=Vector2.zero;foreach(var p in points)c+=p;c/=points.Length;
    float depth=name.Contains("cuff")?.041f:.026f;
    foreach(float z in new[]{depth,-depth}){
      int o=v.Count;v.Add(new Vector3(c.x,c.y,z));
      foreach(var p in points)v.Add(new Vector3(p.x,p.y,z));
      for(int i=0;i<points.Length;i++){
       int j=o+1+i,k=o+1+(i+1)%points.Length;
       if(z>0)tr.AddRange(new[]{o,j,k});else tr.AddRange(new[]{o,k,j});
      }
    }
    int step=points.Length+1;
    for(int i=0;i<points.Length;i++){int j=1+i,k=1+(i+1)%points.Length;tr.AddRange(new[]{j,j+step,k,k,j+step,k+step});}
    mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(tr,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
    AssetDatabase.CreateAsset(mesh,path);
   }
   var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(anchor,false);
   g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=mat;
  }
  Surface("Cut-stock body",new[]{new Vector2(-.20f,-.12f),new Vector2(-.25f,-.60f),new Vector2(-.24f,-.80f),new Vector2(-.08f,-.94f),new Vector2(.30f,-.93f),new Vector2(.55f,-.84f),new Vector2(.62f,-.72f),new Vector2(.55f,-.61f),new Vector2(.28f,-.58f),new Vector2(.20f,-.44f),new Vector2(.24f,-.12f)},scarlet);
  Surface("Cut-stock cuff",new[]{new Vector2(-.23f,-.04f),new Vector2(-.25f,-.22f),new Vector2(.27f,-.24f),new Vector2(.27f,-.06f)},cream);
  Pin(anchor,hook,hook-Vector3.up*size*.12f,.012f);
 }
 static void Bow(Transform parent,Vector3 seat,float width){
  var anchor=new GameObject("Velvet seat ribbon").transform;anchor.SetParent(parent,false);anchor.position=seat;
  var gold=SolidAccent("SeatRibbon",new Color(.94f,.75f,.51f),.23f);
  var fabric=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Original/gaen-cinema-ribbon-64.png");
  if(!fabric)throw new Exception("Missing original lightweight ribbon fabric.");
  gold.mainTexture=fabric;EditorUtility.SetDirty(gold);
  void Loop(string name,float x,float y,float z,float sx,float sy,float sz,float angle){
    var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
    g.name=name;g.transform.SetParent(anchor,false);g.transform.localPosition=width*new Vector3(x,y,z);
    g.transform.localScale=width*new Vector3(sx,sy,sz);g.transform.localRotation=Quaternion.Euler(0,0,angle);
    UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=gold;
  }
  Loop("Ribbon left",-.26f,.05f,0f,.43f,.25f,.07f,18);
  Loop("Ribbon right",.26f,.05f,0f,.43f,.25f,.07f,-18);
  Loop("Ribbon knot",0,0,.025f,.18f,.20f,.12f,0);
  Loop("Ribbon fall left",-.12f,-.20f,0f,.11f,.32f,.055f,-26);
  Loop("Ribbon fall right",.12f,-.20f,0f,.11f,.32f,.055f,26);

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
  var file=Root+"/VariantsV15/"+name+".mat";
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
  var meshPath=Root+"/VariantsV15/OriginalCutSnowflake.asset";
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
  var geometry=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/VariantsV15/BaubleGeo.asset");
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
   AssetDatabase.CreateAsset(geometry,Root+"/VariantsV15/BaubleGeo.asset");
  }
  ball.GetComponent<MeshFilter>().sharedMesh=geometry;
  var suffix=ColorUtility.ToHtmlStringRGB(color);
  var path=Root+"/VariantsV15/Bauble_"+suffix+".mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){
   var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Original/gaen-bauble-ribbon-64.png");
   if(!tex)throw new Exception("Owned original ribbon texture not imported.");
   m=new Material(Shader.Find("Standard"));m.mainTexture=tex;m.color=color;m.SetFloat("_Glossiness",.56f);m.SetFloat("_Metallic",.23f);
   m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*.10f);AssetDatabase.CreateAsset(m,path);
  }
  ball.GetComponent<MeshRenderer>().sharedMaterial=m;
 }
 static Material GarlandGreen(){
  var path=Root+"/VariantsV15/Chill_GarlandPine.mat";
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
   var file=Root+"/VariantsV15/V15_"+label.Replace(' ','_')+"_"+name.Replace(' ','_')+".asset";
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
