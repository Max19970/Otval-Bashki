using Clients;
using UnityEngine;

public class ClientController : MonoBehaviour
{
    [SerializeField] ClientData clientData;
    
    private GameObject bodyInstance;
    private GameObject headInstance;

    private void Start()
    {
        SetUpBody();
    }

    private void SetUpBody()
    {
        bool isMale = Random.value > 0.5f;

        var bodies = isMale ? clientData.maleBodies : clientData.femaleBodies;
        var heads  = isMale ? clientData.maleHeads  : clientData.femaleHeads;

        if (bodies == null || bodies.Count == 0 || heads == null || heads.Count == 0)
        {
            Debug.LogWarning($"ClientController: No {(isMale ? "male" : "female")} bodies/heads assigned in ClientData!");
            return;
        }

        Transform bodyPoint = transform.Find("BodyPoint");
        Transform headPoint = transform.Find("HeadPoint");

        if (bodyPoint == null || headPoint == null)
        {
            Debug.LogError("ClientController: BodyPoint or HeadPoint child not found!");
            return;
        }

        GameObject bodyPrefab = bodies[Random.Range(0, bodies.Count)];
        GameObject headPrefab = heads[Random.Range(0, heads.Count)];

        bodyInstance = Instantiate(bodyPrefab, bodyPoint);
        bodyInstance.transform.localPosition = Vector3.zero;
        bodyInstance.transform.localRotation = Quaternion.identity;

        headInstance = Instantiate(headPrefab, headPoint);
        headInstance.transform.localPosition = Vector3.zero;
        headInstance.transform.localRotation = Quaternion.identity;
    }
}
