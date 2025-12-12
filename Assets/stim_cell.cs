// StimulusCell.cs（挂到 Prefab 根上）
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class StimulusCell : MonoBehaviour
{
    public RawImage objectImage;
    public Image flickerFrame;

    public void SetImage(Texture2D tex)
    {
        if (tex != null)
            objectImage.texture = tex;
    }

    public void Flash()
    {
        StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        flickerFrame.color = new Color(1, 1, 1, 1); // 显示边框
        yield return new WaitForSeconds(0.1f);
        flickerFrame.color = new Color(1, 1, 1, 0); // 隐藏
    }
}