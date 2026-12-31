using UnityEngine;
namespace LittlePrince.Level01
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlanetBackdrop : MonoBehaviour
    {
        public Camera view;
        // Off when a PlanetApproach draws the planet as its own sprite.
        public bool showPlanet = true;
        MaterialPropertyBlock properties;
        Level01Session story;
        float storyBlend;
        void Awake(){story=FindFirstObjectByType<Level01Session>();}
        void LateUpdate()
        {
            transform.position = new Vector3(view.transform.position.x, view.transform.position.y, 5);
            transform.localScale = new Vector3(view.orthographicSize*2*view.aspect, view.orthographicSize*2, 1);
            properties ??= new MaterialPropertyBlock();
            storyBlend=Mathf.MoveTowards(storyBlend,story!=null && story.Ending?1:0,Time.deltaTime);
            properties.SetFloat("_Story",storyBlend);
            properties.SetFloat("_ShowPlanet",showPlanet?1:0);
            properties.SetVector("_Drift", new Vector4(view.transform.position.x*0.002f, view.transform.position.y*0.002f, 0, 0));
            GetComponent<SpriteRenderer>().SetPropertyBlock(properties);
        }
    }
}
