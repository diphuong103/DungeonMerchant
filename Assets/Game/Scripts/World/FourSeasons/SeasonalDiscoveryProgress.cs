using System;
using System.Collections.Generic;
using UnityEngine;

namespace FourSeasonsWorld
{
    public sealed class SeasonalDiscoveryProgress : MonoBehaviour
    {
        private readonly HashSet<string> discovered = new HashSet<string>();
        public event Action Changed;
        public string CurrentRegion { get; private set; } = "Hub";
        public bool Contains(string id) => discovered.Contains(id);
        public List<string> Capture() => new List<string>(discovered);
        public void Restore(List<string> ids)
        {
            discovered.Clear();
            if(ids!=null) foreach(var id in ids) if(id=="Spring" || id=="Summer" || id=="Autumn" || id=="Winter") discovered.Add(id);
        }
        public static bool InSafeHub(Vector2 point) => Rect.MinMaxRect(-19,-17,17,23).Contains(point);
        public static string RegionAt(Vector2 p)
        {
            if(InSafeHub(p))return "Hub";
            return p.y>=21 ? p.x < -5 ? "Spring" : "Summer" : p.x < -5 ? "Winter" : "Autumn";
        }
        void Update()
        {
            if(gameObject.scene.name!="Gameplay" || Time.timeScale<=0 || DungeonMerchant.Core.WorldInputGate.Blocked)return;
            CurrentRegion=RegionAt(transform.position);
            if(CurrentRegion=="Hub" || !discovered.Add(CurrentRegion))return;
            GetComponent<PlayerQuestLog>()?.NotifyEvent("discover:"+CurrentRegion);
            DungeonMerchant.UI.FirstTimeHints.Show("outdoor");
            Changed?.Invoke();
        }
    }
}
