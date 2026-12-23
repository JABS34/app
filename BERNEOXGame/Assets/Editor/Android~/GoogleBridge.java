package com.berneox.app;

import android.app.Activity;
import android.os.CancellationSignal;
import android.os.Handler;
import android.os.Looper;
import android.util.Base64;

import androidx.credentials.ClearCredentialStateRequest;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.ClearCredentialException;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import androidx.credentials.exceptions.NoCredentialException;

import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import com.unity3d.player.UnityPlayer;

import java.security.SecureRandom;
import java.util.concurrent.Executor;

/**
 * Opens the Android window that asks which Google account to use and tells the game the name to show.
 * The token stays here and is forgotten: only a server could check it, and BERNEOX has none yet.
 */
public final class GoogleBridge {
    private static final String METHOD = "OnGoogleAnswer";

    private GoogleBridge() { }

    /** @param host object of the game that receives the answer: a word, a line break and the name. */
    public static void ask(final String webClientId, final String host) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) {
            answer(host, "failed", "");
            return;
        }
        activity.runOnUiThread(() -> {
            try {
                GetSignInWithGoogleOption option = new GetSignInWithGoogleOption.Builder(webClientId).setNonce(nonce()).build();
                GetCredentialRequest request = new GetCredentialRequest.Builder().addCredentialOption(option).build();
                CredentialManager.create(activity).getCredentialAsync(activity, request, new CancellationSignal(), mainThread(),
                    new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                        @Override
                        public void onResult(GetCredentialResponse response) {
                            greet(host, response.getCredential());
                        }

                        @Override
                        public void onError(GetCredentialException error) {
                            answer(host, error instanceof GetCredentialCancellationException ? "cancelled" : error instanceof NoCredentialException ? "none" : "failed", "");
                        }
                    });
            } catch (RuntimeException error) {
                answer(host, "failed", "");
            }
        });
    }

    private static void greet(String host, Credential credential) {
        if (!(credential instanceof CustomCredential)) {
            answer(host, "failed", "");
            return;
        }
        try {
            String name = GoogleIdTokenCredential.createFrom(credential.getData()).getDisplayName();
            answer(host, "done", name == null ? "" : name);
        } catch (Exception error) {
            answer(host, "failed", "");
        }
    }

    /** The next time Android asks again which account to use. */
    public static void forget() {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) return;
        activity.runOnUiThread(() -> CredentialManager.create(activity).clearCredentialStateAsync(new ClearCredentialStateRequest(), new CancellationSignal(), mainThread(),
            new CredentialManagerCallback<Void, ClearCredentialException>() {
                @Override
                public void onResult(Void nothing) { }

                @Override
                public void onError(ClearCredentialException error) { }
            }));
    }

    private static Executor mainThread() {
        Handler handler = new Handler(Looper.getMainLooper());
        return handler::post;
    }

    private static String nonce() {
        byte[] bytes = new byte[32];
        new SecureRandom().nextBytes(bytes);
        return Base64.encodeToString(bytes, Base64.URL_SAFE | Base64.NO_WRAP | Base64.NO_PADDING);
    }

    private static void answer(String host, String word, String name) {
        UnityPlayer.UnitySendMessage(host, METHOD, word + "\n" + name.replace('\n', ' '));
    }
}
