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

/**
 * Asks the server of BERNEOX. It is the only one that knows how many billetes an account has bought.
 * It uses nothing of Android, so it can be tried on a computer against the server itself.
 */
final class TicketServer {
    private static final int PATIENCE = 15000;
    private static final int MOST_BYTES = 8192;

    private TicketServer() { }

    static final class Answer {
        /** The HTTP status, or 0 when there is no connection. */
        final int status;
        final String owner;
        final int bought;
        final int spent;

        private Answer(int status, String owner, int bought, int spent) {
            this.status = status;
            this.owner = owner;
            this.bought = bought;
            this.spent = spent;
        }

        boolean isDone() {
            return status == 200;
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
     * @param spent    paid billetes that this phone has used
     */
    static Answer ask(String address, String idToken, String action, String purchase, int spent) {
        HttpURLConnection connection = null;
        try {
            JSONObject question = new JSONObject().put("action", action).put("spent", spent);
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
            if (status != 200) return new Answer(status, "", 0, 0);
            JSONObject answer = new JSONObject(read(connection.getInputStream()));
            return new Answer(200, answer.getString("owner"), answer.getInt("bought"), answer.getInt("spent"));
        } catch (IOException | JSONException | IllegalArgumentException error) {
            return new Answer(0, "", 0, 0);
        } finally {
            if (connection != null) connection.disconnect();
        }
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
