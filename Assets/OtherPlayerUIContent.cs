using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Panel showing another player: name, portrait, hearts, resources and face-down cards.</summary>
public class OtherPlayerUIContent : MonoBehaviour
{
    [SerializeField] public TextMeshProUGUI nameUI;
    [SerializeField] public TextMeshProUGUI woodUI;
    [SerializeField] public TextMeshProUGUI foodUI;
    [SerializeField] public Animator icon;
    [SerializeField] public List<GameObject> hearts = new List<GameObject>();
    [SerializeField] public List<GameObject> passiveCards = new List<GameObject>();
    [Tooltip("Shown when the player is dead.")]
    [SerializeField] public GameObject deadMark;
    [Tooltip("Shown on the Wendigo's own screen next to... nobody; shown to everybody at the end on the Wendigo.")]
    [SerializeField] public GameObject wendigoMark;
    [Tooltip("Shown while the player is silenced.")]
    [SerializeField] public GameObject muteMark;
}
