//using Unity.Netcode;
//using UnityEngine;

//public class GameManager : NetworkBehaviour
//{
//    public override void OnNetworkSpawn()
//    {
//        if (!IsServer)
//            return;

//        SpawnManager.Instance.SpawnAllPlayers();
//    }
//}


using Unity.Netcode;
using UnityEngine;

public class GameManager : NetworkBehaviour
{
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        SpawnManager.Instance.SpawnAllPlayers();

        ObstacleCourseManager.Instance.CreateCoursesForAllTrainees();
    }
}
