// Desc: 游戏启动引导脚本
// Func: 挂载到 AppMain 场景的根对象上，负责初始化全局服务并跳转到主菜单场景
// Time: 2026-05-04

using UnityEngine;
using UnityEngine.SceneManagement;

public class AppMain : MonoBehaviour
{
    [SerializeField] private string _mainMenuScene = "MainMenu";

    private void Start()
    {
        // 初始化全局服务
        DontDestroyOnLoad(gameObject);

        // 加载主菜单
        SceneManager.LoadScene(_mainMenuScene);
    }
}