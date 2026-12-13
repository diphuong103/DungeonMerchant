using System.Collections.Generic;
using UnityEngine;

namespace FourSeasonsWorld
{
    // Records only objects this placement hid, allowing a safe editor removal.
    public sealed class SeasonalPlacedContent : MonoBehaviour
    {
        public List<GameObject> hiddenProps = new List<GameObject>();
    }
}
