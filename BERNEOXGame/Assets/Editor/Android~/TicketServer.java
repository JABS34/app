package com.berneox.app;

import org.json.JSONException;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.Iterator;

/**
 * Asks the server of BERNEOX. It is the only one that knows what an account has bought.
 * It uses nothing of Android, so it can be tried on a computer against the server itself.
 */
final class TicketServer {
    private static final int PATIENCE = 15000;
    private static final int MOST_BYTES = 8192;

    private TicketServer() { }

    static final class Answer {
        /** The HTTP status, or 0 when there is no connection. */
        final int status;
        /** How Google Play has to name who pays. */
        final String owner;
        /** The account that the paid billetes belong to. The phone says it back with those that it has used. */
        final String account;
        final int bought;
        final int spent;
        /** The passes of the account with their points, as "pase_1=1200", with commas between them. */
        final String passes;

        private Answer(int status) {
            this(status, "", "", 0, 0, "");
        }

        private Answer(int status, String owner, String account, int bought, int spent, String passes) {
            this.status = status;
            this.owner = owner;
            this.account = account;
            this.bought = bought;
            this.spent = spent;
            this.passes = passes;
        }

        boolean isDone() {
            return status == 200;
        }

        boolean hasPass(String id) {
            return ("," + passes).contains("," + id + "=");
        }

        /** Whether the same question can have another answer later. */
        boolean isWorthAsking() {
            return status == 0 || status == 401 || status == 429 || status >= 500;
        }
    }

    /**
     * It waits for the answer: never call it from the thread of the screen.
     *
     * @param idToken  what Google signed about the player; it is sent to nobody else and is not kept
     * @param purchase token of the payment, or null when it is not about one
     * @param account  account that this phone has used billetes of, or an empty text
     * @param spent    how many paid billetes of that account it has used
     * @param points   points of the pass that this phone has
     */
    static Answer ask(String address, String idToken, String action, String purchase, String account, int spent, int points) {
        HttpURLConnection connection = null;
        try {
            JSONObject question = new JSONObject().put("action", action).put("account", account).put("spent", spent).put("points", points);
            if (purchase != null) question.put("purchase", purchase);
            byte[] body = question.toString().getBytes(StandardCharsets.UTF_8);

            connection = (HttpURLConnection) new URL(address).openConnection();
            connection.setRequestMethod("POST");
            connection.setConnectTimeout(PATIENCE);
            connection.setReadTimeout(PATIENCE);
            // The token must not follow the server to another address.
            connection.setInstanceFollowRedirects(false);
            connection.setUseCaches(false);
            connection.setRequestProperty("Content-Type", "application/json; charset=utf-8");
            connection.setRequestProperty("Authorization", "Bearer " + idToken);
            connection.setDoOutput(true);
            connection.setFixedLengthStreamingMode(body.length);
            try (OutputStream out = connection.getOutputStream()) {
                out.write(body);
            }
            int status = connection.getResponseCode();
            if (status != 200) return new Answer(status);
            JSONObject answer = new JSONObject(read(connection.getInputStream()));
            return new Answer(200, answer.getString("owner"), answer.getString("account"), answer.getInt("bought"), answer.getInt("spent"), join(answer.getJSONObject("passes")));
        } catch (IOException | JSONException | IllegalArgumentException error) {
            return new Answer(0);
        } finally {
            if (connection != null) connection.disconnect();
        }
    }

    private static String join(JSONObject passes) throws JSONException {
        StringBuilder all = new StringBuilder();
        for (Iterator<String> names = passes.keys(); names.hasNext(); ) {
            String name = names.next();
            if (all.length() > 0) all.append(',');
            all.append(name).append('=').append(passes.getInt(name));
        }
        return all.toString();
    }

    private static String read(InputStream in) throws IOException {
        try (InputStream source = in) {
            ByteArrayOutputStream all = new ByteArrayOutputStream();
            byte[] part = new byte[1024];
            for (int size = source.read(part); size >= 0; size = source.read(part)) {
                all.write(part, 0, size);
                if (all.size() > MOST_BYTES) throw new IOException("too long");
            }
            return new String(all.toByteArray(), StandardCharsets.UTF_8);
        }
    }
}
