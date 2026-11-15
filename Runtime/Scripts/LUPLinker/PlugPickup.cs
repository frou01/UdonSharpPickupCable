using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace frou01.UdonSharpPickupCable
{
    public class PlugPickup : LUPickUpRC_RootChangeable
    {
        [SerializeField] SocketCatchCollider initialSocket;
        [SerializeField] Terminal linkedTerminal;
        public override void Start()
        {
            base.Start();
            if (crntCatcher == null && initialSocket && initialSocket.validationPickup(this))
            {
                if (CheckTags(initialSocket))
                {
                    crntCatcher = initialSocket;
                    if (crntCatcher.dropTarget)
                    {
                        moveToDropPoint();
                    }
                }
            }
        }

        public Terminal GetTerminal()
        {
            return linkedTerminal;
        }

        public virtual string GetPlugTypeName()
        {
            return null;
        }
    }
}