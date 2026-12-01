using UnityEngine;

namespace Birchfold
{
    // Keep the four survey cameras and their photographs unchanged in Edit Mode.
    [DisallowMultipleComponent]
    public sealed class BirchfoldExplorationSession : MonoBehaviour
    {
        [HideInInspector] public GameObject actors;
        [HideInInspector] public Camera survey, tactical;
        bool started;
        void OnEnable()
        {
            if (!Application.isPlaying || !actors || !tactical || !survey) return;
            survey.enabled=false;survey.tag="Untagged";tactical.tag="MainCamera";
            actors.SetActive(true);started=true;
        }
        void OnDisable()
        {
            if(!started)return;
            started=false;if(actors)actors.SetActive(false);if(tactical)tactical.tag="Untagged";
            if(survey){survey.tag="MainCamera";survey.enabled=true;}
        }
    }
}
