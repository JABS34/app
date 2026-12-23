package com.berneox.app;

import android.app.Activity;
import android.os.CancellationSignal;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Base64;

import androidx.credentials.ClearCredentialStateRequest;
import androidx.credentials.Credential;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.CredentialOption;
import androidx.credentials.CustomCredential;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.ClearCredentialException;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import androidx.credentials.exceptions.NoCredentialException;

import com.google.android.libraries.identity.googleid.GetGoogleIdOption;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import com.unity3d.player.UnityPlayer;

import java.security.SecureRandom;
import java.util.concurrent.Executor;

/**
 * Opens the Android window that asks which Google account to use and tells the game the name to show.
 * The game never sees the token that Google signs. Only BillingBridge uses it, to tell the server who pays.
 */
public final class GoogleBridge {
    private static final String METHOD = "OnGoogleAnswer";
    /** Google gives an hour to each token. */
    private static final long FRESHNESS = 50 * 60 * 1000L;

    private static String lastToken;
    private static long lastTokenAt;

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
            GoogleIdTokenCredential account = GoogleIdTokenCredential.createFrom(credential.getData());
            keep(account.getIdToken());
            String name = account.getDisplayName();
            answer(host, "done", name == null ? "" : name);
        } catch (Exception error) {
            answer(host, "failed", "");
        }
    }

    interface TokenListener {
        /** @param idToken null when there is none. */
        void onToken(String idToken);
    }

    /**
     * What Google signs about the player, for the server of BERNEOX.
     *
     * @param mayAsk whether the window that asks for the account can open if Google does not know which one it is
     */
    static void token(final String webClientId, final boolean mayAsk, final TokenListener listener) {
        String known = kept();
        if (known != null) {
            listener.onToken(known);
            return;
        }
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) {
            listener.onToken(null);
            return;
        }
        GetGoogleIdOption used = new GetGoogleIdOption.Builder().setServerClientId(webClientId).setFilterByAuthorizedAccounts(true).setAutoSelectEnabled(true).setNonce(nonce()).build();
        activity.runOnUiThread(() -> token(activity, used, listener, !mayAsk ? null : () ->
            token(activity, new GetSignInWithGoogleOption.Builder(webClientId).setNonce(nonce()).build(), listener, null)));
    }

    private static void token(Activity activity, CredentialOption option, TokenListener listener, Runnable otherwise) {
        try {
            CredentialManager.create(activity).getCredentialAsync(activity, new GetCredentialRequest.Builder().addCredentialOption(option).build(), new CancellationSignal(), mainThread(),
                new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                    @Override
                    public void onResult(GetCredentialResponse response) {
                        Credential credential = response.getCredential();
                        try {
                            keep(GoogleIdTokenCredential.createFrom(credential.getData()).getIdToken());
                        } catch (Exception error) {
                            keep(null);
                        }
                        listener.onToken(kept());
                    }

                    @Override
                    public void onError(GetCredentialException error) {
                        if (otherwise != null && error instanceof NoCredentialException) otherwise.run();
                        else listener.onToken(null);
                    }
                });
        } catch (RuntimeException error) {
            listener.onToken(null);
        }
    }

    private static synchronized void keep(String idToken) {
        lastToken = idToken;
        lastTokenAt = SystemClock.elapsedRealtime();
    }

    /** What Google signed a while ago, or null. It asks nobody. */
    static synchronized String kept() {
        return lastToken != null && SystemClock.elapsedRealtime() - lastTokenAt < FRESHNESS ? lastToken : null;
    }

    /** The next time Android asks again which account to use. */
    public static void forget() {
        keep(null);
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
