using System;
using UnityEngine;

namespace Wendogo
{
    /// <summary>One player button of the target picker. The game client sets which seat it stands for.</summary>
    public class TargetSelectionUI : MonoBehaviour
    {
        public int Seat { get; set; } = -1;
        public static event Action<int> OnTargetPicked;

        public void TargetSelection()
        {
            if (Seat >= 0) OnTargetPicked?.Invoke(Seat);
        }
    }
}
