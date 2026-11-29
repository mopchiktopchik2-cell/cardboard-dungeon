var YandexGamesBridge = {
    gameObjectName: "CardboardDungeon",
    ysdk: null,
    player: null,
    loadingReadySent: false,
    gameplayActive: false,

    send: function (method, value) {
        if (typeof SendMessage !== "function") return;
        SendMessage(this.gameObjectName, method, value === undefined || value === null ? "" : String(value));
    },

    init: function (gameObjectName) {
        this.gameObjectName = gameObjectName || "CardboardDungeon";
        var bridge = this;

        if (typeof window.YaGames === "undefined") {
            bridge.send("OnSdkError", "YaGames is not defined (local build or SDK not connected)");
            return;
        }

        window.YaGames.init().then(function (ysdk) {
            bridge.ysdk = ysdk;
            var lang = "ru";
            try {
                lang = (ysdk.environment && ysdk.environment.i18n && ysdk.environment.i18n.lang) || "ru";
            } catch (e) {
                lang = "ru";
            }
            bridge.send("OnLanguage", lang);
            bridge.send("OnSdkReady", "1");

            if (ysdk.getPlayer) {
                ysdk.getPlayer().then(function (player) {
                    bridge.player = player;
                    bridge.send("OnPlayerReady", "1");
                }).catch(function (error) {
                    bridge.send("OnSdkError", "getPlayer: " + (error && error.message ? error.message : error));
                });
            }
        }).catch(function (error) {
            bridge.send("OnSdkError", "init: " + (error && error.message ? error.message : error));
        });

        if (typeof document !== "undefined" && !bridge.visibilityBound) {
            bridge.visibilityBound = true;
            document.addEventListener("visibilitychange", function () {
                bridge.send("OnBrowserVisibility", document.hidden ? "0" : "1");
            });
        }
    },

    loadingReady: function () {
        if (this.loadingReadySent || !this.ysdk) return;
        this.loadingReadySent = true;
        try {
            if (this.ysdk.features && this.ysdk.features.LoadingAPI) {
                this.ysdk.features.LoadingAPI.ready();
            }
        } catch (e) {
            console.warn("[YandexSDK] LoadingAPI.ready failed", e);
        }
    },

    gameplayStart: function () {
        if (this.gameplayActive || !this.ysdk) return;
        this.gameplayActive = true;
        try {
            if (this.ysdk.features && this.ysdk.features.GameplayAPI) {
                this.ysdk.features.GameplayAPI.start();
            }
        } catch (e) {
            console.warn("[YandexSDK] GameplayAPI.start failed", e);
        }
    },

    gameplayStop: function () {
        if (!this.gameplayActive || !this.ysdk) return;
        this.gameplayActive = false;
        try {
            if (this.ysdk.features && this.ysdk.features.GameplayAPI) {
                this.ysdk.features.GameplayAPI.stop();
            }
        } catch (e) {
            console.warn("[YandexSDK] GameplayAPI.stop failed", e);
        }
    },

    showFullscreen: function () {
        var bridge = this;
        if (!this.ysdk || !this.ysdk.adv) {
            bridge.send("OnFullscreenClosed", "0");
            return;
        }
        try {
            this.ysdk.adv.showFullscreenAdv({
                callbacks: {
                    onOpen: function () { bridge.send("OnAdOpen", "1"); },
                    onClose: function (wasShown) { bridge.send("OnFullscreenClosed", wasShown ? "1" : "0"); },
                    onError: function (error) {
                        console.warn("[YandexSDK] fullscreen error", error);
                        bridge.send("OnFullscreenClosed", "0");
                    }
                }
            });
        } catch (e) {
            console.warn("[YandexSDK] showFullscreenAdv failed", e);
            bridge.send("OnFullscreenClosed", "0");
        }
    },

    showRewarded: function () {
        var bridge = this;
        if (!this.ysdk || !this.ysdk.adv) {
            bridge.send("OnRewardedClosed", "0");
            return;
        }
        try {
            this.ysdk.adv.showRewardedVideo({
                callbacks: {
                    onOpen: function () { bridge.send("OnAdOpen", "1"); },
                    onRewarded: function () { bridge.send("OnRewarded", "1"); },
                    onClose: function (wasShown) { bridge.send("OnRewardedClosed", wasShown ? "1" : "0"); },
                    onError: function (error) {
                        console.warn("[YandexSDK] rewarded error", error);
                        bridge.send("OnRewardedClosed", "0");
                    }
                }
            });
        } catch (e) {
            console.warn("[YandexSDK] showRewardedVideo failed", e);
            bridge.send("OnRewardedClosed", "0");
        }
    },

    saveData: function (json) {
        if (!this.player || !this.player.setData) return;
        try {
            this.player.setData({ save: json }, true).catch(function (error) {
                console.warn("[YandexSDK] setData failed", error);
            });
        } catch (e) {
            console.warn("[YandexSDK] setData failed", e);
        }
    },

    loadCloud: function () {
        var bridge = this;
        if (!this.player || !this.player.getData) {
            bridge.send("OnCloudError", "player is not ready");
            return;
        }
        try {
            this.player.getData(["save"]).then(function (data) {
                bridge.send("OnCloudSave", data && data.save ? data.save : "");
            }).catch(function (error) {
                bridge.send("OnCloudError", "getData: " + (error && error.message ? error.message : error));
            });
        } catch (e) {
            bridge.send("OnCloudError", "getData: " + e);
        }
    }
};

mergeInto(LibraryManager.library, {
    YandexSDK_Init: function (gameObjectNamePtr) {
        YandexGamesBridge.init(UTF8ToString(gameObjectNamePtr));
    },
    YandexSDK_LoadingReady: function () {
        YandexGamesBridge.loadingReady();
    },
    YandexSDK_GameplayStart: function () {
        YandexGamesBridge.gameplayStart();
    },
    YandexSDK_GameplayStop: function () {
        YandexGamesBridge.gameplayStop();
    },
    YandexSDK_ShowFullscreen: function () {
        YandexGamesBridge.showFullscreen();
    },
    YandexSDK_ShowRewarded: function () {
        YandexGamesBridge.showRewarded();
    },
    YandexSDK_SaveData: function (jsonPtr) {
        YandexGamesBridge.saveData(UTF8ToString(jsonPtr));
    },
    YandexSDK_LoadCloud: function () {
        YandexGamesBridge.loadCloud();
    }
});
