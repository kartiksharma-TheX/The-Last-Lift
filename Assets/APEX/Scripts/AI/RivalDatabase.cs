using System.Collections.Generic;
using UnityEngine;

namespace Apex.AI
{
    /// <summary>
    /// Runtime lookup for all AIRivalData. Generated into Resources by
    /// DataImporter. Auto-fill source when an event doesn't name rivals.
    /// </summary>
    [CreateAssetMenu(menuName = "APEX/Rival Database", fileName = "RivalDatabase")]
    public class RivalDatabase : ScriptableObject
    {
        public List<AIRivalData> Rivals = new List<AIRivalData>();

        public AIRivalData Find(string rivalId)
            => Rivals.Find(r => r != null && r.RivalId == rivalId);

        public static RivalDatabase Load()
            => Resources.Load<RivalDatabase>("RivalDatabase");
    }
}
