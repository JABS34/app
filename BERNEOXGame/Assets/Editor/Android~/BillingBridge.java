package com.berneox.app;

import android.app.Activity;

import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClient.BillingResponseCode;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;
import com.unity3d.player.UnityPlayer;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Sells billetes and the pass with Google Play. It never says what the player has: it takes each payment to the server
 * of BERNEOX, which asks Google about it, and repeats the answer. A payment that could not be taken there
 * stays in Google Play and is tried again the next time that the shop opens. Google gives back by itself the
 * money of those that nobody confirms in three days.
 */
public final class BillingBridge {
    private static final String METHOD = "OnStore";
    private static final Map<String, ProductDetails> PRODUCTS = new ConcurrentHashMap<>();
    /** One by one, so that two payments never cross. */
    private static final ExecutorService WORK = Executors.newSingleThreadExecutor();

    private static BillingClient client;
    private static volatile String host = "", webClientId = "", server = "";
    private static volatile Said said = new Said("", 0, 0);

    private BillingBridge() { }

    /** What the phone says about its player. The three go together: used billetes mean nothing without their account. */
    private static final class Said {
        final String account;
        final int spent, points;

        Said(String account, int spent, int points) {
            this.account = account;
            this.spent = spent;
            this.points = points;
        }
    }

    /** Tells the prices and finishes what was left halfway. */
    public static void open(final String gameObject, final String googleClient, final String address, final String packs, final boolean hasGoogleAccount, final String account, final int spent, final int points) {
        host = gameObject;
        webClientId = googleClient;
        server = address;
        said = new Said(account, spent, points);
        connect(() -> {
            askPrices(packs.split(","));
            if (hasGoogleAccount) settleAll(false);
        }, () -> { });
    }

    /** The server says first who pays, so that nobody else can keep the purchase. */
    public static void buy(final String pack, final String payer, final int spent, final int points) {
        said = new Said(payer, spent, points);
        final Activity activity = UnityPlayer.currentActivity;
        final ProductDetails product = PRODUCTS.get(pack);
        if (activity == null || product == null) {
            answer("failed");
            return;
        }
        GoogleBridge.token(webClientId, true, idToken -> WORK.execute(() -> {
            TicketServer.Answer account = idToken == null ? null : ask(idToken, "balance", null);
            if (account == null || !account.isDone()) {
                answer("account");
                return;
            }
            // Bought on another phone: nobody pays twice for the same pass.
            if (account.hasPass(pack)) {
                tell(account);
                return;
            }
            connect(() -> activity.runOnUiThread(() -> pay(activity, product, account.owner)), () -> answer("failed"));
        }));
    }

    /** Says that some have been used while nobody waits. Without what Google signed a while ago it does nothing: it is said another time. */
    public static void report(final String gameObject, final String address, final String account, final int spent, final int points) {
        host = gameObject;
        server = address;
        said = new Said(account, spent, points);
        final String idToken = GoogleBridge.kept();
        if (idToken == null) return;
        WORK.execute(() -> {
            TicketServer.Answer answer = ask(idToken, "balance", null);
            if (answer.isDone() && answer.account.equals(account)) answer("noted\n" + account + "\n" + answer.spent);
        });
    }

    /** Takes out of the server everything about this account. */
    public static void forget(final String gameObject, final String googleClient, final String address) {
        host = gameObject;
        GoogleBridge.token(googleClient, true, idToken -> WORK.execute(() -> {
            boolean done = idToken != null && TicketServer.ask(address, idToken, "forget", null, "", 0, 0).isDone();
            answer(done ? "forgotten" : "kept");
        }));
    }

    private static void pay(Activity activity, ProductDetails product, String owner) {
        BillingFlowParams.ProductDetailsParams.Builder one = BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(product);
        String offer = offerOf(product).getOfferToken();
        if (offer != null) one.setOfferToken(offer);
        BillingResult result = client.launchBillingFlow(activity, BillingFlowParams.newBuilder()
            .setProductDetailsParamsList(Collections.singletonList(one.build()))
            .setObfuscatedAccountId(owner)
            .build());
        // What happens in the window of Google comes to heard().
        if (result.getResponseCode() != BillingResponseCode.OK) heard(result, null);
    }

    private static void heard(BillingResult result, List<Purchase> purchases) {
        switch (result.getResponseCode()) {
            case BillingResponseCode.OK:
                if (purchases != null && !purchases.isEmpty()) settle(purchases);
                else settleAll(true);
                break;
            case BillingResponseCode.USER_CANCELED:
                answer("cancelled");
                break;
            case BillingResponseCode.ITEM_ALREADY_OWNED:
                // Paid before and not given yet.
                settleAll(true);
                break;
            default:
                answer("failed");
                break;
        }
    }

    private static void askPrices(String[] packs) {
        List<QueryProductDetailsParams.Product> products = new ArrayList<>();
        for (String pack : packs)
            products.add(QueryProductDetailsParams.Product.newBuilder().setProductId(pack).setProductType(BillingClient.ProductType.INAPP).build());
        client.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(products).build(), (result, found) -> {
            if (result.getResponseCode() != BillingResponseCode.OK) return;
            StringBuilder prices = new StringBuilder("prices");
            for (ProductDetails product : found.getProductDetailsList()) {
                if (offerOf(product) == null) continue;
                PRODUCTS.put(product.getProductId(), product);
                prices.append('\n').append(product.getProductId()).append('=').append(offerOf(product).getFormattedPrice());
            }
            answer(prices.toString());
        });
    }

    private static ProductDetails.OneTimePurchaseOfferDetails offerOf(ProductDetails product) {
        return product.getOneTimePurchaseOfferDetails();
    }

    /**
     * Payments that Google keeps because nobody has confirmed them, or only the balance when there are none.
     *
     * @param buying the game waits for the end of a purchase, so it has to hear something in any case.
     */
    private static void settleAll(boolean buying) {
        client.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.INAPP).build(), (result, purchases) -> {
            List<Purchase> paid = new ArrayList<>();
            if (result.getResponseCode() == BillingResponseCode.OK)
                for (Purchase purchase : purchases)
                    if (purchase.getPurchaseState() == Purchase.PurchaseState.PURCHASED) paid.add(purchase);
            if (!paid.isEmpty()) settle(paid);
            else GoogleBridge.token(webClientId, false, idToken -> WORK.execute(() -> {
                TicketServer.Answer account = idToken == null ? null : ask(idToken, "balance", null);
                if (account != null && account.isDone()) tell(account);
                else if (buying) answer("failed");
            }));
        });
    }

    /** However many there are, Google is asked once who the player is. */
    private static void settle(List<Purchase> purchases) {
        List<Purchase> paid = new ArrayList<>();
        for (Purchase purchase : purchases)
            if (purchase.getPurchaseState() == Purchase.PurchaseState.PURCHASED) paid.add(purchase);
        if (paid.size() < purchases.size()) answer("pending");
        if (paid.isEmpty()) return;
        GoogleBridge.token(webClientId, true, idToken -> WORK.execute(() -> {
            if (idToken == null) {
                answer("later");
                return;
            }
            for (Purchase purchase : paid) {
                TicketServer.Answer account = ask(idToken, "buy", purchase.getPurchaseToken());
                if (account.isDone()) tell(account);
                else if (account.isWorthAsking()) answer("later");
                else if (account.status == 402) answer("pending");
                else if (account.status == 409) answer("other");
                else answer("failed");
            }
        }));
    }

    private static TicketServer.Answer ask(String idToken, String action, String purchase) {
        Said now = said;
        return TicketServer.ask(server, idToken, action, purchase, now.account, now.spent, now.points);
    }

    private static void tell(TicketServer.Answer account) {
        answer("settled\n" + account.account + "\n" + account.bought + "\n" + account.spent + "\n" + account.passes);
    }

    private static void connect(Runnable then, Runnable otherwise) {
        final Activity activity = UnityPlayer.currentActivity;
        if (activity == null) {
            otherwise.run();
            return;
        }
        activity.runOnUiThread(() -> {
            if (client == null)
                client = BillingClient.newBuilder(activity.getApplicationContext())
                    .setListener(BillingBridge::heard)
                    .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
                    .enableAutoServiceReconnection()
                    .build();
            if (client.isReady()) {
                then.run();
                return;
            }
            client.startConnection(new BillingClientStateListener() {
                private boolean told;

                @Override
                public void onBillingSetupFinished(BillingResult result) {
                    // Google may call again after a cut: what was asked is done only once.
                    if (told) return;
                    told = true;
                    (result.getResponseCode() == BillingResponseCode.OK ? then : otherwise).run();
                }

                @Override
                public void onBillingServiceDisconnected() {
                    // Cut before it began: whoever waits must hear something.
                    if (told) return;
                    told = true;
                    otherwise.run();
                }
            });
        });
    }

    private static void answer(String message) {
        UnityPlayer.UnitySendMessage(host, METHOD, message);
    }
}
