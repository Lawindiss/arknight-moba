using UnityEngine;

namespace AshLan
{
    // Only attach to the battlefield camera. IMGUI renders the HUD afterwards.
    [DisallowMultipleComponent]
    public sealed class DeathView : MonoBehaviour
    {
        Material grayscale;

        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            if(!grayscale)grayscale=new Material(Resources.Load<Shader>("DeathView"))
                {hideFlags=HideFlags.HideAndDontSave};
            Graphics.Blit(source,destination,grayscale);
        }

        void OnDestroy()
        {
            if(grayscale)Battlefield.DestroyOwned(grayscale);
        }
    }

    public sealed partial class Battlefield
    {
        DeathView deathView;
        bool selfDead;
        void UpdateDeathView()
        {
            bool gray=playerCamera && selfDead && string.IsNullOrEmpty(current?.winner);
            if(gray && !deathView)deathView=camera.gameObject.AddComponent<DeathView>();
            if(deathView && deathView.enabled!=gray)deathView.enabled=gray;
        }
    }
}
