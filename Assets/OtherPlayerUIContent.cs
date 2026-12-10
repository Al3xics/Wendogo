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
    [Tooltip("The ground shadow the character stands on (found by name, Ombre_Personnage, when empty).")]
    [SerializeField] private RectTransform shadow;
    [Tooltip("How far the drawn feet sink into the shadow, in panel units.")]
    [SerializeField] private float footSink = 5f;

    private RuntimeAnimatorController _groundedFor;

    /// <summary>
    /// Puts the character's drawn feet on its shadow. Each character's art has a different empty margin under
    /// the feet, and which character lands in which panel depends on the local seat, so it is done at runtime.
    /// </summary>
    public void StandOnShadow()
    {
        if (icon == null || !icon.isActiveAndEnabled || icon.runtimeAnimatorController == null) return;
        if (icon.runtimeAnimatorController == _groundedFor) return;
        if (shadow == null) shadow = transform.Find("Ombre_Personnage") as RectTransform;
        if (shadow == null || !icon.TryGetComponent(out SpriteRenderer sprite)) return;
        icon.Update(0f); // the first idle frame, the pose the character stands in
        if (sprite.sprite == null) return;
        _groundedFor = icon.runtimeAnimatorController;

        float bottom = float.MaxValue;
        foreach (var v in sprite.sprite.vertices) bottom = Mathf.Min(bottom, v.y); // lowest drawn pixel (tight mesh)
        var t = icon.transform;
        var parent = t.parent;
        var corners = new Vector3[4];
        shadow.GetWorldCorners(corners);
        float ground = parent.InverseTransformPoint((corners[0] + corners[2]) / 2f).y;
        float feet = parent.InverseTransformPoint(t.TransformPoint(new Vector3(0f, bottom, 0f))).y;
        var p = t.localPosition;
        t.localPosition = new Vector3(p.x, p.y + ground - feet - footSink, p.z);
    }
}
