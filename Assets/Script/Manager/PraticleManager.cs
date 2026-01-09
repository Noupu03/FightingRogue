using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PraticleManager : MonoBehaviour
{
    [SerializeField]
    List<StringVFXPair> VFXData;
    [SerializeField]
    Vector3 particlePosition;
    [SerializeField]
    List<Transform> PlayerPosition;

    [SerializeField]
    List<string> where;

    private void Start()
    {
        StickmanPBDRig[] SticManPBDRigData = FindObjectsByType<StickmanPBDRig>(FindObjectsSortMode.None);
        Debug.Log(SticManPBDRigData.Length);
        for (int i = 0;i< SticManPBDRigData.Length;i++)
        {
            Debug.Log($"{i}번째에서 버그 ");
            PlayerPosition.Add(SticManPBDRigData[i].transform);
        }
    }

    public void StartVFX(string who, string VFXname)
    {
        GameObject getVFXData = VFXData.FirstOrDefault(x => x.key == VFXname)?.value;
        Transform target = null;

        for(int i = 0; i< PlayerPosition.Count; i++)
        {
            if (PlayerPosition[i].name == who)
            {
                target = PlayerPosition[i];
            }
        }

        for (int i=0;i< where.Count;i++)
        {
            target.Find(where[i]);
        }
        GameObject child = Instantiate(getVFXData, target);
        child.transform.localPosition = particlePosition;
    }
    //public void endVFX(string who, string VFXname)
}
