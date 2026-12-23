package com.berneox.app;

import android.app.Activity;
import android.os.Bundle;

import com.google.android.libraries.ads.mobile.sdk.MobileAds;
import com.google.android.libraries.ads.mobile.sdk.common.AdLoadCallback;
import com.google.android.libraries.ads.mobile.sdk.common.AdRequest;
import com.google.android.libraries.ads.mobile.sdk.common.AgeRestrictedTreatment;
import com.google.android.libraries.ads.mobile.sdk.common.FullScreenContentError;
import com.google.android.libraries.ads.mobile.sdk.common.LoadAdError;
import com.google.android.libraries.ads.mobile.sdk.common.RequestConfiguration;
import com.google.android.libraries.ads.mobile.sdk.initialization.InitializationConfig;
import com.google.android.libraries.ads.mobile.sdk.rewarded.RewardedAd;
import com.google.android.libraries.ads.mobile.sdk.rewarded.RewardedAdEventCallback;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;
import com.unity3d.player.UnityPlayer;

/**
 * The advertisement that the player chooses to see in order to go on, from Google AdMob. BERNEOX is for people
 * from 13 on and does not know the age of anybody, so everybody gets the treatment of a teenager: no
 * personalised advertisements and none that are not for that age.
 */
public final class AdsBridge {
    private static final String METHOD = "OnAd";

    private static String host = "";
    private static boolean started;
    private static volatile RewardedAd waiting;

    private AdsBridge() { }

    /** Brings one advertisement. The game hears "ready" or "none". */
    public static void prepare(final String adMobApplication, final String unit, final String gameObject) {
        host = gameObject;
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) {
            answer("none");
            return;
        }
        activity.runOnUiThread(() -> {
            ConsentRequestParameters teenagers = new ConsentRequestParameters.Builder().setTagForUnderAgeOfConsent(true).build();
            ConsentInformation consent = UserMessagingPlatform.getConsentInformation(activity);
            // Google decides whether something has to be asked in the country of the player. Without an answer
            // now, what was decided the last time counts.
            consent.requestConsentInfoUpdate(activity, teenagers,
                () -> UserMessagingPlatform.loadAndShowConsentFormIfRequired(activity, error -> load(activity, consent, adMobApplication, unit)),
                error -> load(activity, consent, adMobApplication, unit));
        });
    }

    private static void load(Activity activity, ConsentInformation consent, String adMobApplication, String unit) {
        if (consent.getPrivacyOptionsRequirementStatus() == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED) answer("choices");
        if (!consent.canRequestAds()) {
            answer("none");
            return;
        }
        if (started) {
            request(unit);
            return;
        }
        started = true;
        // Google asks for the start to be outside the thread of the screen.
        new Thread(() -> {
            RequestConfiguration teenagers = new RequestConfiguration.Builder()
                .setAgeRestrictedTreatment(AgeRestrictedTreatment.TEEN)
                .setMaxAdContentRating(RequestConfiguration.MaxAdContentRating.MAX_AD_CONTENT_RATING_PG)
                .build();
            MobileAds.initialize(activity.getApplicationContext(), new InitializationConfig.Builder(adMobApplication).setRequestConfiguration(teenagers).build(), status -> request(unit));
        }, "BERNEOX ads").start();
    }

    private static void request(String unit) {
        Bundle notPersonalised = new Bundle();
        notPersonalised.putString("npa", "1");
        RewardedAd.load(new AdRequest.Builder(unit).setGoogleExtrasBundle(notPersonalised).build(), new AdLoadCallback<RewardedAd>() {
            @Override
            public void onAdLoaded(RewardedAd ad) {
                waiting = ad;
                answer("ready");
            }

            @Override
            public void onAdFailedToLoad(LoadAdError error) {
                waiting = null;
                answer("none");
            }
        });
    }

    /** Opens it. The game hears "seen" when it was watched to the end, and "closed" when it goes away. */
    public static void show() {
        final Activity activity = UnityPlayer.currentActivity;
        final RewardedAd ad = waiting;
        waiting = null;
        if (activity == null || ad == null) {
            answer("failed");
            return;
        }
        activity.runOnUiThread(() -> {
            ad.setAdEventCallback(new RewardedAdEventCallback() {
                @Override
                public void onAdDismissedFullScreenContent() {
                    answer("closed");
                }

                @Override
                public void onAdFailedToShowFullScreenContent(FullScreenContentError error) {
                    answer("failed");
                }
            });
            ad.show(activity, reward -> answer("seen"));
        });
    }

    /** Opens again the choices about privacy, where the law of the country gives them. */
    public static void privacy() {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;
        activity.runOnUiThread(() -> UserMessagingPlatform.showPrivacyOptionsForm(activity, error -> { }));
    }

    private static void answer(String word) {
        UnityPlayer.UnitySendMessage(host, METHOD, word);
    }
}
