using UnityEngine;

namespace VanTu.MP1
{
    public sealed class VisitorAppearance : MonoBehaviour
    {
        [System.Serializable]
        public struct Option
        {
            public string id;
            public Renderer renderer;
        }

        public string bodyId;
        public Option[] hairstyles;
        public Option[] outfits;

        public bool Apply(string hairId, string outfitId)
        {
            var hair = Find(hairstyles, hairId);
            var outfit = Find(outfits, outfitId);
            if (!hair || !outfit)
                return false;

            SetVisible(hairstyles, hair);
            SetVisible(outfits, outfit);
            return true;
        }

        internal void RestoreSavedOptions(string hairId, string outfitId)
        {
            SetVisible(hairstyles, FindSavedOrDefault(hairstyles, hairId));
            SetVisible(outfits, FindSavedOrDefault(outfits, outfitId));
        }

        private static Renderer FindSavedOrDefault(Option[] options, string id)
        {
            var saved = Find(options, id);
            if (saved)
                return saved;

            foreach (var option in options)
            {
                if (option.renderer)
                    return option.renderer;
            }
            return null;
        }

        private static Renderer Find(Option[] options, string id)
        {
            foreach (var option in options)
            {
                if (option.id == id && option.renderer)
                    return option.renderer;
            }
            return null;
        }

        private static void SetVisible(Option[] options, Renderer selected)
        {
            foreach (var option in options)
            {
                if (option.renderer)
                    option.renderer.gameObject.SetActive(option.renderer == selected);
            }
        }
    }
}
