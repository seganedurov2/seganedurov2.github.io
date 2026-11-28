using System.Collections.Generic;
using System.Linq;
using Emporium.Core.Data;

namespace Emporium.Core.Engines
{
    /// <summary>Порт `hierarchyEngine.ts` — иерархия надзирателей/подчинённых.</summary>
    public static class HierarchyEngine
    {
        public static CampaignState PromoteToOverseer(CampaignState state, string charId)
        {
            if (state.roster.All(c => c.id != charId)) return state;
            state.roster = state.roster.Select(c => c.id == charId ? WithManagerialRole(c, "overseer") : c).ToList();
            return state;
        }

        public static CampaignState DemoteFromOverseer(CampaignState state, string charId)
        {
            state.roster = state.roster.Select(c => c.id == charId ? WithManagerialRole(c, "none") : c).ToList();
            return state;
        }

        public static CampaignState AssignOverseer(CampaignState state, string overseerId, string subordinateId)
        {
            if (overseerId == subordinateId) return state;
            var overseer = state.roster.FirstOrDefault(c => c.id == overseerId);
            if (overseer == null || overseer.managerialRole != "overseer") return state;
            state.roster = state.roster.Select(c => c.id == subordinateId ? WithManagedBy(c, overseerId) : c).ToList();
            return state;
        }

        public static CampaignState RemoveOverseerLink(CampaignState state, string subordinateId)
        {
            state.roster = state.roster.Select(c => c.id == subordinateId ? WithManagedBy(c, null) : c).ToList();
            return state;
        }

        public static CampaignState ClearAllSubordinates(CampaignState state, string overseerId)
        {
            state.roster = state.roster.Select(c => c.managedBy == overseerId ? WithManagedBy(c, null) : c).ToList();
            return state;
        }

        public static List<Character> GetSubordinates(CampaignState state, string overseerId)
        {
            return state.roster.Where(c => c.managedBy == overseerId).ToList();
        }

        private static Character WithManagerialRole(Character c, string role)
        {
            c.managerialRole = role;
            return c;
        }

        private static Character WithManagedBy(Character c, string? overseerId)
        {
            c.managedBy = overseerId;
            return c;
        }
    }
}
