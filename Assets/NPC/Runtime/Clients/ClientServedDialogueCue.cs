using System;
using Otval.Dialogue;
using UnityEngine;

namespace Otval.NPC
{
    [Serializable]
    public struct ClientServedDialogueCue
    {
        [SerializeField, Min(1)] private int totalServedClients;
        [SerializeField] private DialogueData dialogue;

        public ClientServedDialogueCue(int totalServedClients, DialogueData dialogue)
        {
            this.totalServedClients = Mathf.Max(1, totalServedClients);
            this.dialogue = dialogue;
        }

        public int TotalServedClients => Mathf.Max(1, totalServedClients);
        public DialogueData Dialogue => dialogue;
        public bool IsValid => dialogue != null;
    }
}
