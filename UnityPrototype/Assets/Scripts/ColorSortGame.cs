using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ColorSortArabic.Runtime
{
    public sealed class ColorSortGame : MonoBehaviour
    {
        private static readonly Color[] Palette = {
            new Color(.92f,.22f,.22f), new Color(.14f,.53f,.96f), new Color(.98f,.62f,.12f)
        };
        private static readonly int[][][] Levels = {
            new[] { new[] {0,1,2,0}, new[] {1,2,0,1}, new[] {2,0,1,2}, new int[0], new int[0] },
            new[] { new[] {2,1,0,2}, new[] {0,2,1,0}, new[] {1,0,2,1}, new int[0], new int[0] }
        };
        private readonly Transform[] tubes = new Transform[5];
        private readonly Collider[] tubeHits = new Collider[5];
        private readonly List<Transform>[] marbles = new List<Transform>[5];
        private SortBoardState board;
        private Material[] marbleMaterials;
        private Material glassMaterial;
        private Material floorMaterial;
        private Camera sceneCamera;
        private int selected = -1;
        private bool animating;
        private string message = "المس أنبوباً لاختيار الكرة العلوية";
        private GUIStyle panelStyle, labelStyle, buttonStyle;
        private Texture2D panelTexture, buttonTexture;

        private void Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            QualitySettings.vSyncCount = 0;
            board = new SortBoardState(4, Levels);
            marbleMaterials = new Material[Palette.Length];
            for (int i=0;i<Palette.Length;i++) marbleMaterials[i] = Lit(Palette[i],.05f,.95f);
            glassMaterial = Glass();
            floorMaterial = Lit(new Color(.12f,.05f,.03f),.12f,.4f);
            BuildStage();
            RefreshMarbles();
        }

        private void BuildStage()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.27f,.30f,.36f);
            var cameraObject = new GameObject("Main Camera");
            sceneCamera = cameraObject.AddComponent<Camera>();
            cameraObject.tag = "MainCamera";
            sceneCamera.orthographic = true;
            sceneCamera.orthographicSize = 7.2f;
            sceneCamera.backgroundColor = new Color(.035f,.045f,.075f);
            cameraObject.transform.position = new Vector3(0,0,-15);

            var lightObject = new GameObject("Warm Key Light");
            var key = lightObject.AddComponent<Light>();
            key.type = LightType.Directional; key.color = new Color(1f,.78f,.52f);
            key.intensity = 1.35f; key.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(38,-28,0);

            var fillObject = new GameObject("Cool Fill Light");
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional; fill.color = new Color(.4f,.6f,1f);
            fill.intensity = .4f; fillObject.transform.rotation = Quaternion.Euler(18,145,0);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Walnut Stage"; floor.transform.position = new Vector3(0,-4,.5f);
            floor.transform.localScale = new Vector3(12,.35f,3);
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

            Vector3[] positions = {
                new Vector3(-2.35f,1.25f,0), new Vector3(0,1.25f,0), new Vector3(2.35f,1.25f,0),
                new Vector3(-1.18f,-2.55f,0), new Vector3(1.18f,-2.55f,0)
            };
            for (int i=0;i<tubes.Length;i++)
            {
                marbles[i] = new List<Transform>();
                var tubeRoot = new GameObject("Tube Root "+(i+1));
                tubeRoot.transform.position = positions[i];
                var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tube.name = "Glass Tube "+(i+1); tube.transform.SetParent(tubeRoot.transform,false);
                tube.transform.localScale = new Vector3(1.2f,1.85f,1.2f);
                tube.GetComponent<Renderer>().sharedMaterial = glassMaterial;
                Destroy(tube.GetComponent<Collider>());
                var hitArea = tubeRoot.AddComponent<BoxCollider>();
                hitArea.size = new Vector3(1.6f,3.9f,1.1f);
                tubes[i] = tubeRoot.transform; tubeHits[i] = hitArea;
            }
        }

        private void Update()
        {
            if (board == null || board.IsSolved || animating || !Pressed()) return;
            Vector2 point = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            if (OverHud(point)) return;
            if (!Physics.Raycast(sceneCamera.ScreenPointToRay(point), out RaycastHit hit)) return;
            int tapped = -1;
            for (int i=0;i<tubeHits.Length;i++) if (hit.collider == tubeHits[i]) { tapped=i; break; }
            if (tapped < 0) return;
            if (selected < 0)
            {
                if (board.CountInTube(tapped)==0) { message="الأنبوب فارغ"; return; }
                selected=tapped; message="اختر أنبوباً فارغاً أو من اللون نفسه"; return;
            }
            if (selected == tapped) { selected=-1; message="تم إلغاء الاختيار"; return; }
            int source = selected;
            if (board.TryMoveTop(source,tapped))
            {
                Transform moving = marbles[source][marbles[source].Count-1];
                marbles[source].RemoveAt(marbles[source].Count-1);
                marbles[tapped].Add(moving);
                selected=-1;
                message=board.IsSolved ? "أحسنت! اكتمل المستوى" : "نقلة موفقة";
                StartCoroutine(AnimateTransfer(moving,tapped,board.CountInTube(tapped)-1));
            }
            else { selected=-1; message="هذه النقلة غير متاحة"; }
        }

        private bool Pressed() => Input.GetMouseButtonDown(0) ||
            (Input.touchCount>0 && Input.GetTouch(0).phase==TouchPhase.Began);

        private bool OverHud(Vector2 p)
        {
            float scale=Mathf.Clamp(Screen.width/420f,.8f,1.4f);
            float safeTop=Screen.height-Screen.safeArea.yMax;
            return p.y>=Screen.height-safeTop-122f*scale || p.y<=Screen.safeArea.yMin+76f*scale;
        }

        private IEnumerator AnimateTransfer(Transform marble,int targetTube,int targetSlot)
        {
            animating=true;
            Vector3 start=marble.position;
            Vector3 destination=tubes[targetTube].TransformPoint(new Vector3(0,-1.24f+targetSlot*.63f,-.12f));
            Vector3 control=(start+destination)*.5f+Vector3.up*1.25f;
            Vector3 scale=marble.localScale;
            const float duration=.48f;
            float elapsed=0;
            while(elapsed<duration)
            {
                elapsed+=Time.deltaTime;
                float t=Mathf.Clamp01(elapsed/duration);
                float eased=t*t*(3f-2f*t), inverse=1f-eased;
                marble.position=inverse*inverse*start+2f*inverse*eased*control+eased*eased*destination;
                float stretch=Mathf.Sin(t*Mathf.PI);
                marble.localScale=new Vector3(scale.x*(1f-.035f*stretch),scale.y*(1f+.05f*stretch),scale.z*(1f-.035f*stretch));
                yield return null;
            }
            marble.SetParent(tubes[targetTube],true);
            marble.localPosition=new Vector3(0,-1.24f+targetSlot*.63f,-.12f);
            marble.localScale=scale;
            animating=false;
        }

        private void RefreshMarbles()
        {
            for (int tube=0;tube<tubes.Length;tube++)
            {
                foreach (Transform old in marbles[tube]) if (old!=null) Destroy(old.gameObject);
                marbles[tube].Clear();
                for(int slot=0;slot<board.CountInTube(tube);slot++)
                {
                    var marble=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    marble.name="Marble"; marble.transform.SetParent(tubes[tube],false);
                    marble.transform.localPosition=new Vector3(0,-1.24f+slot*.63f,-.12f);
                    marble.transform.localScale=Vector3.one*.62f;
                    marble.GetComponent<Renderer>().sharedMaterial=marbleMaterials[board.ColorAt(tube,slot)];
                    Destroy(marble.GetComponent<Collider>());
                    marbles[tube].Add(marble.transform);
                }
            }
        }

        private static Material Lit(Color color,float metallic,float smoothness)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) throw new System.InvalidOperationException("URP Lit shader is missing.");
            var material=new Material(shader){color=color};
            material.SetFloat("_Metallic",metallic); material.SetFloat("_Smoothness",smoothness);
            return material;
        }

        private static Material Glass()
        {
            var material=Lit(new Color(.55f,.75f,.9f,.2f),.08f,.96f);
            material.SetFloat("_Surface",1f); material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha); material.SetFloat("_ZWrite",0f);
            material.SetFloat("_Cull",(float)CullMode.Off); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType","Transparent"); material.renderQueue=(int)RenderQueue.Transparent;
            return material;
        }

        private void OnGUI()
        {
            if(board==null)return; Styles();
            float scale=Mathf.Clamp(Screen.width/420f,.8f,1.4f), margin=14f*scale, width=Screen.width-margin*2;
            float top=Screen.height-Screen.safeArea.yMax+12f*scale, gap=8f*scale, height=54f*scale;
            GUI.Box(new Rect(margin,top,width,108f*scale),GUIContent.none,panelStyle);
            GUI.Label(new Rect(margin+8,top+5,width-16,54f*scale),message,labelStyle);
            GUI.Label(new Rect(margin+8,top+59*scale,width-16,38*scale),
                "المستوى "+(board.LevelIndex+1)+"    الحركات "+board.MoveCount,labelStyle);
            float bw=(width-gap*2)/3, y=Screen.height-Screen.safeArea.yMin-height-14*scale;
            GUI.enabled=board.CanUndo&&!animating;
            if(GUI.Button(new Rect(margin,y,bw,height),"تراجع",buttonStyle)&&board.Undo())
            { selected=-1; message="تم التراجع عن النقلة"; RefreshMarbles(); }
            GUI.enabled=!animating;
            if(GUI.Button(new Rect(margin+bw+gap,y,bw,height),"إعادة",buttonStyle))
            { board.Restart(); selected=-1; message="بدأ المستوى من جديد"; RefreshMarbles(); }
            GUI.enabled=!animating&&board.IsSolved&&board.HasNextLevel;
            if(GUI.Button(new Rect(margin+2*(bw+gap),y,bw,height),"التالي",buttonStyle)&&board.NextLevel())
            { selected=-1; message="المستوى التالي"; RefreshMarbles(); }
            GUI.enabled=true;
        }

        private void Styles()
        {
            if(panelStyle!=null)return;
            panelTexture=Solid(new Color(.02f,.03f,.05f,.9f)); buttonTexture=Solid(new Color(.52f,.32f,.12f,.98f));
            panelStyle=new GUIStyle(GUI.skin.box); panelStyle.normal.background=panelTexture;
            labelStyle=new GUIStyle(GUI.skin.label); labelStyle.alignment=TextAnchor.MiddleCenter;
            labelStyle.fontSize=Mathf.Clamp(Screen.width/32,16,24); labelStyle.fontStyle=FontStyle.Bold;
            labelStyle.wordWrap=true; labelStyle.normal.textColor=new Color(.97f,.94f,.86f);
            buttonStyle=new GUIStyle(GUI.skin.button); buttonStyle.alignment=TextAnchor.MiddleCenter;
            buttonStyle.fontSize=Mathf.Clamp(Screen.width/28,16,22); buttonStyle.fontStyle=FontStyle.Bold;
            buttonStyle.normal.background=buttonTexture; buttonStyle.normal.textColor=Color.white;
        }

        private static Texture2D Solid(Color color)
        {
            var texture=new Texture2D(1,1,TextureFormat.RGBA32,false);
            texture.hideFlags=HideFlags.HideAndDontSave; texture.SetPixel(0,0,color); texture.Apply(); return texture;
        }
        private void OnDestroy()
        {
            if(panelTexture!=null)Destroy(panelTexture);
            if(buttonTexture!=null)Destroy(buttonTexture);
            if(marbleMaterials!=null)foreach(Material material in marbleMaterials)if(material!=null)Destroy(material);
            if(glassMaterial!=null)Destroy(glassMaterial);
            if(floorMaterial!=null)Destroy(floorMaterial);
        }
    }
}