// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
package cn.xsm.xlog;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.text.ParseException;
import java.text.SimpleDateFormat;
import java.util.Arrays;
import java.util.Date;
import java.util.HashSet;
import java.util.Locale;
import java.util.Set;

final class AccessRecord {

    enum Reason {
        OK, EMPTY, FIELD, DATE, STATUS, BYTES, REQUEST, PATH, UA, RT
    }

    private static final Set<String> METHODS =
            new HashSet<>(Arrays.asList("GET", "POST", "HEAD"));

    String ip;
    String session;
    Date time;
    String method;
    String path;
    String protocol;
    int status;
    long bytes;
    String referer;
    String agent;
    double elapsed;

    static ParseResult parseLine(String raw) {
        if (raw == null || raw.trim().isEmpty()) {
            return new ParseResult(Reason.EMPTY, null);
        }

        String text = raw.replace("\r", "").replace("\n", "").trim();
        Cursor cursor = new Cursor(text);

        String ip = cursor.token();
        String ident = cursor.token();
        String session = cursor.token();
        cursor.skipSpaces();

        if (ip == null || !"-".equals(ident) || session == null
                || cursor.atEnd() || text.charAt(cursor.pos) != '[') {
            return new ParseResult(Reason.FIELD, null);
        }

        int close = text.indexOf(']', cursor.pos);
        if (close < 0) {
            return new ParseResult(Reason.FIELD, null);
        }

        String timeText = text.substring(cursor.pos + 1, close);
        cursor.pos = close + 1;

        String request = cursor.quoted();
        String statusText = cursor.token();
        String bytesText = cursor.token();
        String referer = cursor.quoted();
        String agent = cursor.quoted();
        String elapsedText = cursor.token();

        if (request == null || statusText == null || bytesText == null
                || referer == null || agent == null || elapsedText == null) {
            return new ParseResult(Reason.FIELD, null);
        }

        SimpleDateFormat timeFormat =
                new SimpleDateFormat("dd/MMM/yyyy:HH:mm:ss Z", Locale.ENGLISH);
        timeFormat.setLenient(false);
        Date time;
        try {
            time = timeFormat.parse(timeText);
        } catch (ParseException e) {
            return new ParseResult(Reason.DATE, null);
        }

        int status;
        try {
            status = Integer.parseInt(statusText);
            if (status < 100 || status > 599) {
                return new ParseResult(Reason.STATUS, null);
            }
        } catch (NumberFormatException e) {
            return new ParseResult(Reason.STATUS, null);
        }

        long bytes;
        try {
            bytes = Long.parseLong(bytesText);
            if (bytes < 0) {
                return new ParseResult(Reason.BYTES, null);
            }
        } catch (NumberFormatException e) {
            return new ParseResult(Reason.BYTES, null);
        }

        double elapsed;
        try {
            elapsed = Double.parseDouble(elapsedText);
            if (elapsed < 0) {
                return new ParseResult(Reason.RT, null);
            }
        } catch (NumberFormatException e) {
            return new ParseResult(Reason.RT, null);
        }

        String[] parts = request.split(" ");
        if (parts.length != 3 || !METHODS.contains(parts[0])) {
            return new ParseResult(Reason.REQUEST, null);
        }

        if (!parts[1].startsWith("/")) {
            return new ParseResult(Reason.PATH, null);
        }

        if (agent.trim().isEmpty()) {
            return new ParseResult(Reason.UA, null);
        }

        AccessRecord record = new AccessRecord();
        record.ip = ip;
        record.session = session;
        record.time = time;
        record.method = parts[0];
        record.path = parts[1];
        record.protocol = parts[2];
        record.status = status;
        record.bytes = bytes;
        record.referer = referer;
        record.agent = agent;
        record.elapsed = elapsed;
        return new ParseResult(Reason.OK, record);
    }

    String eventId(String normalizedTime) {
        String seed = ip + '|' + session + '|' + normalizedTime + '|' + method + ' ' + path
                + '|' + status + '|' + bytes + '|' + elapsed;
        try {
            MessageDigest digest = MessageDigest.getInstance("MD5");
            byte[] hash = digest.digest(seed.getBytes(StandardCharsets.UTF_8));
            StringBuilder builder = new StringBuilder(32);
            for (byte b : hash) {
                builder.append(String.format("%02x", b));
            }
            return builder.toString();
        } catch (NoSuchAlgorithmException e) {
            throw new IllegalStateException(e);
        }
    }

    static String sanitize(String value) {
        return value.replace(",", "%2C")
                .replace("\t", "%09")
                .replace("\n", "%20")
                .replace("\r", "%20");
    }

    static final class ParseResult {
        final Reason reason;
        final AccessRecord record;

        ParseResult(Reason reason, AccessRecord record) {
            this.reason = reason;
            this.record = record;
        }
    }

    private static final class Cursor {
        final String text;
        int pos;

        Cursor(String text) {
            this.text = text;
        }

        boolean atEnd() {
            return pos >= text.length();
        }

        void skipSpaces() {
            while (pos < text.length() && text.charAt(pos) == ' ') {
                pos++;
            }
        }

        String token() {
            skipSpaces();
            if (pos >= text.length()) {
                return null;
            }
            int start = pos;
            while (pos < text.length() && text.charAt(pos) != ' ') {
                pos++;
            }
            return text.substring(start, pos);
        }

        String quoted() {
            skipSpaces();
            if (pos >= text.length() || text.charAt(pos) != '"') {
                return null;
            }
            pos++;
            int start = pos;
            while (pos < text.length() && text.charAt(pos) != '"') {
                pos++;
            }
            if (pos >= text.length()) {
                return null;
            }
            String value = text.substring(start, pos);
            pos++;
            return value;
        }
    }
}
