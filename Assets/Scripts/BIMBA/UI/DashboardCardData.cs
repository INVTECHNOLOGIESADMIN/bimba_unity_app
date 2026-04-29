using UnityEngine;

namespace BIMBA.UI
{
    public enum CardType
    {
        Projects,
        Assets3D,
        Clients,
        AccessRequests,
        Account
    }

    /// <summary>ScriptableObject that holds live data for a single dashboard card, bindable to Firebase.</summary>
    [CreateAssetMenu(menuName = "BIMBA/Dashboard Card Data", fileName = "CardData_New")]
    public class DashboardCardData : ScriptableObject
    {
        [Header("Identity")]
        public CardType cardType;
        public string   cardTitle  = "Card";
        public string   cardSubtitle = "";

        [Header("Counter")]
        public int  count       = 0;
        public string counterLabel = "ITEMS"; // e.g. "PROJECTS", "ASSETS"

        [Header("Accent Color")]
        public Color accentColor   = Color.white;
        public Color cardBgColor   = new Color(0.07f, 0.10f, 0.15f, 1f);
    }
}
