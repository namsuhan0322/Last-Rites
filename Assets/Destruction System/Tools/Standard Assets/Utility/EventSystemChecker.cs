using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class EventSystemChecker : MonoBehaviour
{
    //public GameObject eventSystem;

	// Use this for initialization
	void Awake ()
	{
	    if(!FindObjectOfType<EventSystem>())
        {
           //Instantiate(eventSystem);
            GameObject obj = new GameObject("EventSystem");
            obj.AddComponent<EventSystem>();
            // [L1] 6000.6 에서는 forceModuleActive 사용이 컴파일 오류 (CS0619 — StandaloneInputModule 을 강제로 깨울 필요가 없음) (결정 L1-13)
            obj.AddComponent<StandaloneInputModule>();
        }
	}
}
