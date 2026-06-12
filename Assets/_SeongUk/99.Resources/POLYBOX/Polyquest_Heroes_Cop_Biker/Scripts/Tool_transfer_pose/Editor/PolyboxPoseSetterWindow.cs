using System.Collections.Generic;
using System.Collections;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor;

public class PolyboxPoseSetterWindow : EditorWindow
{
    GUIStyle BoxStyle;
    GUIStyle BackgroundStyle;
    GUIStyle ButtonStyle;
    GUIStyle DragBox;
    GUIStyle LableStyle;
    GUIStyle ListBoxStyle;

    [System.Serializable]
    public class SubMaterials
    {
        public List<Material> SubMaterial = new List<Material>();
    }
    [System.Serializable]
    public class LODRenderers
    {
        public List<Renderer> SubLODRenderers = new List<Renderer>();
        public List<GameObject> SubLODGO = new List<GameObject>();
        public List<SubMaterials> SubMaterialGroup = new List<SubMaterials>();
    }
    public List<LODRenderers> LODRenderersList = new List<LODRenderers>();

    public class Bone
    {
        public string BoneName;
        public Transform BoneTransform;
    }
    public Transform GrabbedPoseObjectTransform;
    string GrabbedPoseObjectString = "Select parent object" + "\n" + " to grab pose from";
    public List<Bone> BoneList = new List<Bone>();

    public Transform ToPoseRoot;
    string ToPoseObjectString = "Selected Parent(s) to" + "\n" + " pose has no Root object";


    string PushMatToLowerLODString = "No Parent selected to Push" + "\n" + "Material IDs to lower LODs";

    string GrabMatObjectString = "Select parent" + "\n" + "to grab MAT IDs";
    string PushMatObjectString = "Select parent(s)" + "\n" + "to Push Material IDs";

    GameObject[] GrabMatIDObj;

    public Transform GrabbedPoseObjectRotationOnlyTransform;
    string GrabbedPoseObjectRotationOnlyString = "Select parent object" + "\n" + " to grab rotation pose from";
    public List<Bone> BoneListRotationOnly = new List<Bone>();

    public Transform ToPoseRotationOnlyRoot;
    string ToPoseObjectRotationOnlyString = "Selected Parent(s) to" + "\n" + " rotation pose has no Root object";

    [MenuItem("PolyBox/PoseSetter")]
    static void OpenLaunchRBMassSetter()
    {
        PolyboxPoseSetterWindow.LaunchPoseSetter();
    }

    public static void LaunchPoseSetter()
    {
        var win = EditorWindow.GetWindow<PolyboxPoseSetterWindow>(false, "Polybox pose setter", true);
        win.minSize = new Vector2(500f, 225f);
    }

    void OnGUI()
    {
        GenerateStyle();

        GUILayout.BeginVertical(BackgroundStyle);
        {
            GUILayout.Box("Polybox pose setter", BoxStyle, GUILayout.Height(20), GUILayout.ExpandWidth(true));

            //-------------------------------------------------------

            EditorGUILayout.LabelField("Selected objects need to be called Root to be a valid selection", LableStyle, GUILayout.ExpandWidth(true));
            GUILayout.Space(2);

            //-------------------------------------------------------

            GUILayout.BeginHorizontal();
            {

                if (GUILayout.Button(GrabbedPoseObjectString, ButtonStyle, GUILayout.MinWidth(250), GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true)))
                {
                    var obj = Selection.gameObjects;
                    if (obj.Length > 0)
                    {
                        var alltransforms = obj[0].GetComponentsInChildren<Transform>();
                        GrabbedPoseObjectTransform = null;
                        foreach (var trans in alltransforms)
                        {
                            if (trans.name == "Root")
                            {
                                GrabbedPoseObjectTransform = trans.gameObject.transform;
                                GrabPose();
                                break;
                            }
                        }

                        if (GrabbedPoseObjectTransform == null) //No objects selected or selected object not called Root
                        {
                            GrabbedPoseObjectString = "Select Root Object" + "\n" + " to grab pose from";
                            ToPoseObjectString = "No pose stored";
                        }
                        else
                        {
                            GrabbedPoseObjectString = GrabbedPoseObjectTransform.parent.name + "\n" + "root selected to" + "\n" + " grab pose from";
                            ToPoseObjectString = "Select parent(s)" + "\n" + "object to pose";
                        }
                    }
                }

                if (GUILayout.Button(ToPoseObjectString, ButtonStyle, GUILayout.MinWidth(250), GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true)))
                {
                    var obj = Selection.gameObjects;
                    if (obj.Length > 0)
                    {
                        foreach (var selectObj in obj)
                        {
                            var alltransforms = selectObj.GetComponentsInChildren<Transform>();
                            ToPoseRoot = null;
                            foreach (var trans in alltransforms)
                            {
                                if (trans.name == "Root")
                                {
                                    ToPoseRoot = trans.gameObject.transform;
                                    ApplyPose();
                                    break;
                                }
                                else
                                {
                                    ToPoseObjectString = selectObj + "\n" + "has no Root object to pose";
                                }
                            }
                        }

                        if (ToPoseRoot == null) //No objects selected or selected object not called Root
                        {
                            ToPoseObjectString = "Selected Parent to" + "\n" + " pose has no Root object";
                        }
                        else
                        {
                            ToPoseObjectString = "Posed successfully";
                        }
                    }
                }


            }
            GUILayout.EndHorizontal();

            //-------------------------------------------------------

            GUILayout.BeginHorizontal();
            {

                if (GUILayout.Button(GrabMatObjectString, ButtonStyle, GUILayout.MinWidth(250), GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true)))
                {
                    GrabMatIDObj = Selection.gameObjects;
                    LODRenderersList.Clear();
                    if (GrabMatIDObj.Length > 0)
                    {
                        LODGroup lodGroup = null;
                        lodGroup = GrabMatIDObj[0].GetComponent<LODGroup>();

                        var lodComp = lodGroup.GetLODs(); // culling group isn't in this array
                        for (int p = 0; p < lodComp.Length; p++)
                        {
                            var newLODRen = new LODRenderers();
                            foreach (var ren in lodComp[p].renderers)
                            {
                                newLODRen.SubLODRenderers.Add(ren);
                                newLODRen.SubLODGO.Add(ren.gameObject);
                                var newSubMaterials = new SubMaterials();
                                ren.GetSharedMaterials(newSubMaterials.SubMaterial);
                                newLODRen.SubMaterialGroup.Add(newSubMaterials);
                            }
                            LODRenderersList.Add(newLODRen);
                        }

                        if (lodGroup == null) //No objects selected or selected object not called Root
                        {
                            GrabMatObjectString = "No LOD group on " + "\n" + GrabMatIDObj[0].name;
                        }
                        else
                        {
                            GrabMatObjectString = GrabMatIDObj[0].name + "\n" + "LOD group stored";
                        }
                    }
                }

                if (GUILayout.Button(PushMatObjectString, ButtonStyle, GUILayout.MinWidth(250), GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true)))
                {
                    var matIDObj = Selection.gameObjects;
                    if (matIDObj.Length > 0)
                    {
                        LODGroup lodGroup = null;
                        foreach (var set in matIDObj)
                        {
                            lodGroup = set.GetComponent<LODGroup>();
                            var lodComp = lodGroup.GetLODs(); // culling group isn't in this array

                            for (int i = 0; i < lodComp.Length; i++)
                            {
                                for (int j = 0; j < lodComp[i].renderers.Length; j++)
                                {
                                    lodComp[i].renderers[j].gameObject.SetActive(LODRenderersList[i].SubLODGO[j].activeSelf);
                                    for (int k = 0; k < lodComp[i].renderers[j].sharedMaterials.Length; k++)
                                    {
                                        lodComp[i].renderers[j].sharedMaterials = LODRenderersList[i].SubMaterialGroup[j].SubMaterial.ToArray();
                                    }
                                }

                            }
                        }

                        if (lodGroup == null) //No objects selected or selected object not called Root
                        {
                            PushMatObjectString = "No LOD on selected" + "\n" + "to apply stored LOD" + "\n" + "material ID to";
                        }
                        else
                        {
                            PushMatObjectString = "material IDs applied";
                        }
                    }
                }

            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            {
                if (GrabMatIDObj == null)
                    PushMatToLowerLODString = "No Parent selected to Push" + "\n" + "Material IDs to lower LODs";
                else
                {
                    if (GrabMatIDObj.Length > 0)
                        PushMatToLowerLODString = GrabMatIDObj[0].name + "\n" + "stored to push material IDs to lower LODs";
                    else
                        PushMatToLowerLODString = "No Parent selected to Push" + "\n" + "Material IDs to lower LODs";
                }

                if (GUILayout.Button(PushMatToLowerLODString, ButtonStyle, GUILayout.MinWidth(250), GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true)))
                {
                    for (int i = 1; i < LODRenderersList.Count; i++)
                    {
                        for (int j = 0; j < LODRenderersList[i].SubLODRenderers.Count; j++)
                        {
                            LODRenderersList[i].SubLODRenderers[j].gameObject.SetActive(LODRenderersList[0].SubLODGO[j].activeSelf);
                            LODRenderersList[i].SubLODRenderers[j].sharedMaterials = LODRenderersList[0].SubMaterialGroup[j].SubMaterial.ToArray();
                        }
                    }
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            {

                if (GUILayout.Button(GrabbedPoseObjectRotationOnlyString, ButtonStyle, GUILayout.MinWidth(250), GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true)))
                {
                    var obj = Selection.gameObjects;
                    if (obj.Length > 0)
                    {
                        var alltransforms = obj[0].GetComponentsInChildren<Transform>();
                        GrabbedPoseObjectRotationOnlyTransform = null;
                        foreach (var trans in alltransforms)
                        {
                            if (trans.name == "Root")
                            {
                                GrabbedPoseObjectRotationOnlyTransform = trans.gameObject.transform;
                                GrabPoseRotation();
                                break;
                            }
                        }

                        if (GrabbedPoseObjectRotationOnlyTransform == null) //No objects selected or selected object not called Root
                        {
                            GrabbedPoseObjectRotationOnlyString = "Select Root Object" + "\n" + " to grab rotation pose from";
                            ToPoseObjectRotationOnlyString = "No pose stored";
                        }
                        else
                        {
                            GrabbedPoseObjectRotationOnlyString = GrabbedPoseObjectRotationOnlyTransform.parent.name + "\n" + "root selected to" + "\n" + " grab pose from";
                            ToPoseObjectRotationOnlyString = "Select parent(s)" + "\n" + "object to pose";
                        }
                    }
                }

                if (GUILayout.Button(ToPoseObjectRotationOnlyString, ButtonStyle, GUILayout.MinWidth(250), GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true)))
                {
                    var obj = Selection.gameObjects;
                    if (obj.Length > 0)
                    {
                        foreach (var selectObj in obj)
                        {
                            var alltransforms = selectObj.GetComponentsInChildren<Transform>();
                            ToPoseRotationOnlyRoot = null;
                            foreach (var trans in alltransforms)
                            {
                                if (trans.name == "Root")
                                {
                                    ToPoseRotationOnlyRoot = trans.gameObject.transform;
                                    ApplyPoseRotation();
                                    break;
                                }
                                else
                                {
                                    ToPoseObjectRotationOnlyString = selectObj + "\n" + "has no Root object to rotation pose";
                                }
                            }
                        }

                        if (ToPoseRoot == null) //No objects selected or selected object not called Root
                        {
                            ToPoseObjectRotationOnlyString = "Selected Parent to" + "\n" + " rotation pose has no Root object";
                        }
                        else
                        {
                            ToPoseObjectRotationOnlyString = "Rotation posed successfully";
                        }
                    }
                }


            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndVertical();
        Repaint();
    }

    void GrabPose()
    {
        BoneList.Clear();
        var boneTransforms = GrabbedPoseObjectTransform.GetComponentsInChildren<Transform>(true);
        foreach (var bone in boneTransforms)
        {
            Bone newTargetBone = new Bone();
            newTargetBone.BoneTransform = bone;
            newTargetBone.BoneName = bone.gameObject.name;
            BoneList.Add(newTargetBone);
        }
    }

    void ApplyPose()
    {
        var boneTransforms = ToPoseRoot.GetComponentsInChildren<Transform>(true);
        foreach (var targetBone in boneTransforms)
        {
            foreach (var storedBone in BoneList)
            {
                if (targetBone.gameObject.name == storedBone.BoneName)
                {
                    targetBone.transform.localPosition = storedBone.BoneTransform.localPosition;
                    targetBone.transform.localRotation = storedBone.BoneTransform.localRotation;
                    break;
                }
            }
        }
    }

    void GrabPoseRotation()
    {
        BoneList.Clear();
        var boneTransforms = GrabbedPoseObjectRotationOnlyTransform.GetComponentsInChildren<Transform>(true);
        foreach (var bone in boneTransforms)
        {
            Bone newTargetBone = new Bone();
            newTargetBone.BoneTransform = bone;
            newTargetBone.BoneName = bone.gameObject.name;
            BoneList.Add(newTargetBone);
        }
    }

    void ApplyPoseRotation()
    {
        var boneTransforms = ToPoseRotationOnlyRoot.GetComponentsInChildren<Transform>(true);
        foreach (var targetBone in boneTransforms)
        {
            foreach (var storedBone in BoneList)
            {
                if (targetBone.gameObject.name == storedBone.BoneName)
                {
                    //targetBone.transform.localPosition = storedBone.BoneTransform.localPosition;
                    targetBone.transform.localRotation = storedBone.BoneTransform.localRotation;
                    break;
                }
            }
        }
    }

    void SavePrefabChanges(GameObject gameObj)
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(gameObj);
        var prefabStage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
        if (prefabStage != null)
        {
            EditorSceneManager.MarkSceneDirty(prefabStage.scene);
        }
#endif
    }

    void GenerateStyle()
    {
        BackgroundStyle = new GUIStyle();
        BackgroundStyle.normal.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_Grey");
        BackgroundStyle.border = new RectOffset(8, 8, 8, 8);

        ListBoxStyle = new GUIStyle();
        ListBoxStyle.normal.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_DarkOrange");
        ListBoxStyle.fontStyle = FontStyle.Normal;
        ListBoxStyle.alignment = TextAnchor.MiddleCenter;
        ListBoxStyle.normal.textColor = Color.white;
        ListBoxStyle.fontSize = 10;
        ListBoxStyle.border = new RectOffset(8, 8, 8, 8);
        ListBoxStyle.margin = new RectOffset(4, 4, 4, 4);

        LableStyle = new GUIStyle();
        LableStyle.normal.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_DarkGreen");
        LableStyle.border = new RectOffset(8, 8, 8, 8);
        LableStyle.margin = new RectOffset(4, 4, 4, 4);
        LableStyle.normal.textColor = Color.white;
        LableStyle.fontSize = 12;
        LableStyle.fontStyle = FontStyle.Normal;
        LableStyle.alignment = TextAnchor.MiddleCenter;

        ButtonStyle = new GUIStyle();
        ButtonStyle.normal.textColor = Color.grey;
        ButtonStyle.active.textColor = Color.white;
        ButtonStyle.hover.textColor = Color.white;
        ButtonStyle.onNormal.textColor = Color.white;
        ButtonStyle.onActive.textColor = Color.white;
        ButtonStyle.onHover.textColor = Color.white;
        ButtonStyle.fontSize = 20;
        ButtonStyle.fontStyle = FontStyle.Bold;
        ButtonStyle.alignment = TextAnchor.MiddleCenter;
        ButtonStyle.normal.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_Purple");
        ButtonStyle.active.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_LightOrange");
        ButtonStyle.hover.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_Orange");
        ButtonStyle.onNormal.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_DarkOrange");
        ButtonStyle.onActive.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_LightOrange");
        ButtonStyle.onHover.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_Orange");
        ButtonStyle.border = new RectOffset(8, 8, 8, 8);
        ButtonStyle.margin = new RectOffset(4, 4, 4, 4);

        DragBox = new GUIStyle();
        DragBox.normal.textColor = Color.grey;
        DragBox.active.textColor = Color.white;
        DragBox.hover.textColor = Color.white;
        DragBox.onNormal.textColor = Color.white;
        DragBox.onActive.textColor = Color.white;
        DragBox.onHover.textColor = Color.white;
        DragBox.fontSize = 12;
        DragBox.fontStyle = FontStyle.Bold;
        DragBox.alignment = TextAnchor.MiddleCenter;
        DragBox.normal.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_Purple");
        DragBox.active.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_LightOrange");
        DragBox.hover.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_Orange");
        DragBox.onNormal.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_DarkOrange");
        DragBox.onActive.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_LightOrange");
        DragBox.onHover.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_Orange");
        DragBox.border = new RectOffset(8, 8, 8, 8);
        DragBox.margin = new RectOffset(4, 4, 4, 4);

        BoxStyle = new GUIStyle();
        BoxStyle.normal.textColor = new Color(0.15f, 0.15f, 0.15f);
        BoxStyle.fontSize = 16;
        BoxStyle.fontStyle = FontStyle.Bold;
        BoxStyle.alignment = TextAnchor.MiddleCenter;
        BoxStyle.normal.background = (Texture2D)Resources.Load("EditorWindowTextures/Box_Background_Red");
        BoxStyle.border = new RectOffset(8, 8, 8, 8);
        BoxStyle.margin = new RectOffset(4, 4, 4, 4);
    }
}
