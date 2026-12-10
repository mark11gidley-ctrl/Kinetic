using UnityEngine;
namespace ParkourTag.Arena
{
    public sealed class ArenaMaterialOwner:MonoBehaviour
    {
        public Material Material;
        void OnDestroy(){if(Material)Destroy(Material);}
    }
}
