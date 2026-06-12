using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public static class AsyncImageLoader
{
    public static IEnumerator LoadIntoImage(string url, Image target, Sprite fallback = null)
    {
        if (target == null)
            yield break;

        using var request = UnityWebRequestTexture.GetTexture(url);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            if (fallback != null) target.sprite = fallback;
            yield break;
        }

        var texture = DownloadHandlerTexture.GetContent(request);
        var sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );

        target.sprite = sprite;
    }
}