using UnityEngine;

namespace DawnOfPlay.HitMaster
{
    /// <summary>All hero skins. The order within a hero is the skin's number (see Skins), so new ones go to the end.</summary>
    public class SkinBook : ScriptableObject
    {
        public HeroSkin[] list = new HeroSkin[0];
    }
}
