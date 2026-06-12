using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GrabMaterialIDs : MonoBehaviour
{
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

    public LODGroup GrabFrom;
    public LODGroup[] SetTo;

    public List<LODRenderers> LODRenderersList = new List<LODRenderers>();

    [ExposeMethodInEditor]
    void GrabIDs()
    {
        LODRenderersList.Clear();
        var lodGroup = GrabFrom;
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
    }

    [ExposeMethodInEditor]
    void SetIDs()
    {
        foreach (var set in SetTo)
        {
            var lodGroup = set;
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
    }

    [ExposeMethodInEditor]
    void SetLocalLODIDs()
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
