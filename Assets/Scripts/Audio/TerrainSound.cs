using UnityEngine;
using UnityEngine.SceneManagement;

public class TerrainSound : MonoBehaviour
{
    [SerializeField] private TerrainData mTerrainData;

    public static int terrainSoundIndex = 0;

    private GameObject player;
    private int alphamapWidth = 0;
    private int alphamapHeight = 0;
    float[,,] mSplatmapData;
    int mNumTextures;

    private bool init = false;

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += Init;
    }
    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= Init;
    }

    private void Init(Scene current, Scene next)
    {
        if (next.name == "MainMenuScene")
        {
            init = false;
            return;
        }
        else
        {
            player = FindAnyObjectByType<PlayerController>().gameObject;
            if(Terrain.activeTerrain != null)
            {
                mTerrainData = Terrain.activeTerrain.terrainData;
                init = true;
            }
        }
    }

    void Start()
    {
        alphamapWidth = mTerrainData.alphamapWidth;
        alphamapHeight = mTerrainData.alphamapHeight;

        mSplatmapData = mTerrainData.GetAlphamaps(0, 0, alphamapWidth, alphamapHeight);
        mNumTextures = mSplatmapData.Length / (alphamapWidth * alphamapHeight);
    }



    private Vector3 ConvertToSplatMapCoordinate(Vector3 playerPos)
    {
        Vector3 vecRet = new Vector3();
        Terrain ter = Terrain.activeTerrain;
        Vector3 terPosition = ter.transform.position;
        vecRet.x = ((playerPos.x - terPosition.x) / ter.terrainData.size.x) * ter.terrainData.alphamapWidth;
        vecRet.z = ((playerPos.z - terPosition.z) / ter.terrainData.size.z) * ter.terrainData.alphamapHeight;
        return vecRet;
    }

    void Update()
    {
        terrainSoundIndex = GetActiveTerrainTextureIdx();
    }

    int GetActiveTerrainTextureIdx()
    {
        if (!init)
            return 0;
        if(Terrain.activeTerrain == null)
            return 0;
        if (player == null)
            return 0;

        Vector3 playerPos = player.transform.position;
        Vector3 TerrainCord = ConvertToSplatMapCoordinate(playerPos);
        int ret = 0;
        float comp = 0f;
        for (int i = 0; i < mNumTextures; i++)
        {
            if (comp < mSplatmapData[(int)TerrainCord.z, (int)TerrainCord.x, i])
                ret = i;
        }
        return ret;
    }
}
