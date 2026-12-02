using UnityEngine;

namespace CircusGame.PreShow
{
    /// <summary>
    /// Grey-box posts that mark the four job places (SH-2). Local only and without colliders; the real look comes later.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PreShowView : MonoBehaviour
    {
        /// <summary>Builds one post per job. The material may be null.</summary>
        public void Initialize(Material baseMaterial)
        {
            for (var i = 1; i <= PreShowRoles.JobCount; i++)
            {
                var role = (PreShowRole)i;
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "PreShowPost " + role;
                post.transform.SetParent(transform, false);
                post.transform.position = PreShowSpots.Of(role) + new Vector3(0f, 0.6f, 0f);
                post.transform.localScale = new Vector3(0.7f, 1.2f, 0.7f);
                Destroy(post.GetComponent<Collider>());
                var renderer = post.GetComponent<Renderer>();
                if (baseMaterial != null)
                {
                    renderer.sharedMaterial = baseMaterial;
                }
            }
        }
    }
}
