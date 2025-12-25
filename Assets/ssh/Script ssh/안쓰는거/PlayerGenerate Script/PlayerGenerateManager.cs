using UnityEngine;

public class PlayerGenerateManager : MonoBehaviour
{
    [SerializeField] private GameObject characterPrefab;

    void Start()
    {
        // P1持失
        GameObject p1 = Instantiate(characterPrefab, new Vector3(-5, 0, 0), Quaternion.identity);
        p1.GetComponent<PlayerInputScript>().SetActionMap("P1");

        // P2持失
        GameObject p2 = Instantiate(characterPrefab, new Vector3(5, 0, 0), Quaternion.identity);
        p2.GetComponent<PlayerInputScript>().SetActionMap("P2");
    }
}
