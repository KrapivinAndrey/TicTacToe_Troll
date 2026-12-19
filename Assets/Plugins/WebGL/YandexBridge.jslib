mergeInto(LibraryManager.library, {
  FiveInARowReady: function () {
    if (window.__fiveInARowReadySent) return;
    window.__fiveInARowReadySent = true;
    var host = window.location.hostname.toLowerCase();
    if (!host.endsWith("yandex.net") && !host.endsWith("yandex.com") &&
        !host.endsWith("yandex.ru")) {
      console.info("Yandex SDK: локальная заглушка; LoadingAPI.ready не вызывается");
      return;
    }
    function sdkReady() {
      if (!window.YaGames || !window.YaGames.init) {
        console.warn("Yandex SDK недоступен");
        return;
      }
      window.YaGames.init().then(function (ysdk) {
        window.__fiveInARowSdk = ysdk;
        if (ysdk.features && ysdk.features.LoadingAPI &&
            ysdk.features.LoadingAPI.ready) {
          ysdk.features.LoadingAPI.ready();
        }
      }).catch(function (error) {
        console.error("Yandex SDK init:", error);
      });
    }
    if (window.YaGames) { sdkReady(); return; }
    var script = document.createElement("script");
    script.src = "/sdk.js";
    script.async = true;
    script.onload = sdkReady;
    script.onerror = function () { console.warn("Yandex SDK script недоступен"); };
    document.head.appendChild(script);
  }
});
