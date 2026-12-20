package ai.spritemotion.app;

import android.app.Activity;
import android.app.Dialog;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.provider.OpenableColumns;
import android.util.Base64;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Color;
import android.view.ViewGroup;
import android.widget.FrameLayout;

import com.getcapacitor.JSObject;
import com.getcapacitor.Plugin;
import com.getcapacitor.PluginCall;
import com.getcapacitor.PluginMethod;
import com.getcapacitor.annotation.ActivityCallback;
import com.getcapacitor.annotation.CapacitorPlugin;
import com.openbone.android.FontSource;
import com.openbone.android.ImageSource;
import com.openbone.android.OpenBoneView;
import com.openbone.android.SoundSource;
import com.openbone.runtime.FiredEvent;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.ByteArrayInputStream;
import java.util.UUID;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;

import kotlin.Unit;
import kotlin.jvm.functions.Function1;

/**
 * Narrow OpenBone bridge. Documents and referenced assets must already be under
 * filesDir/projects. No arbitrary filesystem paths or script evaluation are exposed.
 */
@CapacitorPlugin(name = "OpenBone")
public class OpenBonePlugin extends Plugin {
    private static final long MAX_DOCUMENT_BYTES = 5L * 1024L * 1024L;
    private static final long MAX_ARCHIVE_BYTES = 30L * 1024L * 1024L;
    private static final long MAX_PROJECT_BYTES = 100L * 1024L * 1024L;
    private static final int MAX_ARCHIVE_ENTRIES = 256;
    private static final long MAX_ASSET_BYTES = 20L * 1024L * 1024L;
    private static final long MAX_IMAGE_PIXELS = 8_000_000L;

    private Dialog playerDialog;
    private OpenBoneView playerView;

    @PluginMethod
    public void openDocument(PluginCall call) {
        String relativePath = call.getString("relativePath");
        if (relativePath == null || relativePath.trim().isEmpty()) {
            call.reject("relativePath is required");
            return;
        }
        File projectsRoot = new File(getContext().getFilesDir(), "projects");
        try {
            File root = projectsRoot.getCanonicalFile();
            File document = new File(root, relativePath).getCanonicalFile();
            if (!isInside(root, document) || !document.isFile()) {
                call.reject("Document must be an existing file inside the private projects directory");
                return;
            }
            String lower = document.getName().toLowerCase(java.util.Locale.ROOT);
            if (!(lower.endsWith(".obone") || lower.endsWith(".obonb"))) {
                call.reject("Only .obone and .obonb documents are supported");
                return;
            }
            if (document.length() <= 0 || document.length() > MAX_DOCUMENT_BYTES) {
                call.reject("Document is empty or exceeds the 5 MB safety limit");
                return;
            }
            byte[] bytes = readLimited(document, MAX_DOCUMENT_BYTES);
            File documentDirectory = document.getParentFile();

            ImageSource images = new ImageSource() {
                @Override public Bitmap load(String src) {
                    Bitmap embedded = decodeEmbeddedImage(src);
                    if (embedded != null) {
                        if ((long) embedded.getWidth() * embedded.getHeight() > MAX_IMAGE_PIXELS) {
                            embedded.recycle();
                            return null;
                        }
                        return embedded;
                    }
                    File asset = resolveChild(documentDirectory, src);
                    if (asset == null || !asset.isFile() || asset.length() > MAX_ASSET_BYTES) return null;
                    BitmapFactory.Options bounds = new BitmapFactory.Options();
                    bounds.inJustDecodeBounds = true;
                    BitmapFactory.decodeFile(asset.getAbsolutePath(), bounds);
                    if (bounds.outWidth <= 0 || bounds.outHeight <= 0 ||
                        (long) bounds.outWidth * bounds.outHeight > MAX_IMAGE_PIXELS) return null;
                    BitmapFactory.Options options = new BitmapFactory.Options();
                    options.inPreferredConfig = Bitmap.Config.ARGB_8888;
                    return BitmapFactory.decodeFile(asset.getAbsolutePath(), options);
                }
            };

            SoundSource sounds = new SoundSource() {
                @Override public byte[] load(String src) {
                    byte[] embedded = SoundSource.Companion.decodeDataUrl(src);
                    if (embedded != null) return embedded.length <= MAX_ASSET_BYTES ? embedded : null;
                    File asset = resolveChild(documentDirectory, src);
                    if (asset == null || !asset.isFile() || asset.length() > MAX_ASSET_BYTES) return null;
                    try {
                        return readLimited(asset, MAX_ASSET_BYTES);
                    } catch (IOException ex) {
                        return null;
                    }
                }
            };
            FontSource fonts = sounds::load;

            String stateMachine = call.getString("stateMachine");
            getActivity().runOnUiThread(() -> {
                try {
                    closePlayer();
                    OpenBoneView next = new OpenBoneView(getContext());
                    next.setAudioEnabled(false);
                    next.setFit(OpenBoneView.Fit.CONTAIN);
                    next.setBackgroundColor(Color.TRANSPARENT);
                    next.load(bytes, images, sounds, fonts);
                    if (stateMachine != null && !stateMachine.trim().isEmpty()) {
                        next.useStateMachine(stateMachine);
                    }
                    next.onEvent(new Function1<FiredEvent, Unit>() {
                        @Override public Unit invoke(FiredEvent event) {
                            JSObject payload = new JSObject();
                            payload.put("name", event.name);
                            payload.put("id", event.id);
                            payload.put("time", event.time);
                            payload.put("animation", event.animation);
                            notifyListeners("openBoneEvent", payload);
                            return Unit.INSTANCE;
                        }
                    });
                    Dialog dialog = new Dialog(getActivity());
                    FrameLayout frame = new FrameLayout(getContext());
                    frame.setBackgroundColor(Color.TRANSPARENT);
                    frame.addView(next, new FrameLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
                    dialog.setContentView(frame);
                    dialog.setCancelable(true);
                    dialog.setOnDismissListener(ignored -> {
                        next.release();
                        if (playerView == next) playerView = null;
                        if (playerDialog == dialog) playerDialog = null;
                    });
                    playerView = next;
                    playerDialog = dialog;
                    dialog.show();
                    if (dialog.getWindow() != null) {
                        dialog.getWindow().setLayout(
                            ViewGroup.LayoutParams.MATCH_PARENT,
                            ViewGroup.LayoutParams.MATCH_PARENT);
                    }
                    JSObject result = new JSObject();
                    result.put("opened", true);
                    result.put("document", document.getName());
                    call.resolve(result);
                } catch (Exception ex) {
                    closePlayer();
                    call.reject("Could not open OpenBone document: " + ex.getMessage(), ex);
                }
            });
        } catch (Exception ex) {
            call.reject("Could not validate OpenBone document: " + ex.getMessage(), ex);
        }
    }

    @PluginMethod
    public void pickDocument(PluginCall call) {
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.setType("*/*");
        startActivityForResult(call, intent, "handleDocumentPicked");
    }

    @ActivityCallback
    private void handleDocumentPicked(PluginCall call, androidx.activity.result.ActivityResult result) {
        if (call == null) return;
        if (result.getResultCode() != Activity.RESULT_OK || result.getData() == null ||
            result.getData().getData() == null) {
            call.reject("No OpenBone document was selected");
            return;
        }
        Uri uri = result.getData().getData();
        String displayName = "character.obone";
        try (Cursor cursor = getContext().getContentResolver().query(
            uri, new String[] { OpenableColumns.DISPLAY_NAME }, null, null, null)) {
            if (cursor != null && cursor.moveToFirst()) {
                int column = cursor.getColumnIndex(OpenableColumns.DISPLAY_NAME);
                if (column >= 0) displayName = cursor.getString(column);
            }
            String lower = displayName.toLowerCase(java.util.Locale.ROOT);
            if (!(lower.endsWith(".obone") || lower.endsWith(".obonb"))) {
                call.reject("Select an .obone or .obonb document");
                return;
            }
            File root = new File(getContext().getFilesDir(), "projects");
            File project = new File(root, "import-" + UUID.randomUUID());
            if (!project.mkdirs() && !project.isDirectory()) {
                call.reject("Could not create private project storage");
                return;
            }
            File importedDocument;
            try (InputStream input = getContext().getContentResolver().openInputStream(uri)) {
                if (input == null) throw new IOException("Could not open selected document");
                if (lower.endsWith(".zip")) {
                    importedDocument = extractProjectZip(input, project);
                } else {
                    String safeName = displayName.replaceAll("[^A-Za-z0-9._-]", "_");
                    importedDocument = new File(project, safeName);
                    byte[] bytes = readLimited(input, MAX_DOCUMENT_BYTES);
                    if (bytes.length == 0) throw new IOException("Selected document is empty");
                    try (java.io.FileOutputStream output = new java.io.FileOutputStream(importedDocument)) {
                        output.write(bytes);
                    }
                }
            }
            String projectPath = project.getCanonicalPath();
            String documentPath = importedDocument.getCanonicalPath();
            String relativeDocument = project.getName() + "/" +
                documentPath.substring(projectPath.length() + 1).replace(File.separatorChar, '/');
            JSObject payload = new JSObject();
            payload.put("relativePath", relativeDocument);
            payload.put("fileName", importedDocument.getName());
            payload.put("note", "Imported into private app storage. ZIP entries are path-checked and size-limited.");
            call.resolve(payload);
        } catch (Exception ex) {
            call.reject("Could not import selected OpenBone document: " + ex.getMessage(), ex);
        }
    }

    @PluginMethod
    public void setInput(PluginCall call) {
        OpenBoneView current = playerView;
        String name = call.getString("name");
        Object value = call.getData().opt("value");
        if (current == null) { call.reject("No OpenBone document is open"); return; }
        if (name == null || name.trim().isEmpty() ||
            !(value instanceof Boolean || value instanceof Number || value instanceof String)) {
            call.reject("name and a Boolean, Number or String value are required");
            return;
        }
        current.set(name, value);
        call.resolve();
    }

    @PluginMethod
    public void fire(PluginCall call) {
        OpenBoneView current = playerView;
        String trigger = call.getString("trigger");
        if (current == null) { call.reject("No OpenBone document is open"); return; }
        if (trigger == null || trigger.trim().isEmpty()) { call.reject("trigger is required"); return; }
        current.fire(trigger);
        call.resolve();
    }

    @PluginMethod
    public void play(PluginCall call) {
        OpenBoneView current = playerView;
        String animation = call.getString("animation");
        if (current == null) { call.reject("No OpenBone document is open"); return; }
        if (animation == null || animation.trim().isEmpty()) { call.reject("animation is required"); return; }
        boolean loop = call.getData().optBoolean("loop", true);
        int track = call.getData().optInt("track", 0);
        if (track < 0 || track > 7) { call.reject("track must be between 0 and 7"); return; }
        current.play(animation, loop, track);
        call.resolve();
    }

    @PluginMethod
    public void pause(PluginCall call) {
        if (playerView == null) { call.reject("No OpenBone document is open"); return; }
        playerView.setPlaying(false);
        call.resolve();
    }

    @PluginMethod
    public void resume(PluginCall call) {
        if (playerView == null) { call.reject("No OpenBone document is open"); return; }
        playerView.setPlaying(true);
        call.resolve();
    }

    @PluginMethod
    public void close(PluginCall call) {
        getActivity().runOnUiThread(this::closePlayer);
        call.resolve();
    }

    private void closePlayer() {
        Dialog dialog = playerDialog;
        if (dialog != null && dialog.isShowing()) {
            dialog.dismiss();
        } else if (playerView != null) {
            playerView.release();
            playerView = null;
        }
        playerDialog = null;
    }

    private static File extractProjectZip(InputStream input, File projectDirectory) throws IOException {
        byte[] archive = readLimited(input, MAX_ARCHIVE_BYTES);
        File root = projectDirectory.getCanonicalFile();
        File document = null;
        long expandedBytes = 0;
        int entries = 0;
        try (ZipInputStream zip = new ZipInputStream(new ByteArrayInputStream(archive))) {
            ZipEntry entry;
            byte[] buffer = new byte[8192];
            while ((entry = zip.getNextEntry()) != null) {
                if (++entries > MAX_ARCHIVE_ENTRIES) throw new IOException("Project ZIP has too many entries");
                String name = entry.getName();
                if (name == null || name.isEmpty() || name.startsWith("/") ||
                    name.contains("\\") || name.matches("^[A-Za-z]:.*")) {
                    throw new IOException("Project ZIP contains an unsafe entry path");
                }
                File target = new File(root, name).getCanonicalFile();
                if (!isInside(root, target)) throw new IOException("Project ZIP path escapes its project folder");
                if (entry.isDirectory()) {
                    if (!target.mkdirs() && !target.isDirectory()) throw new IOException("Could not create project folder");
                } else {
                    File parent = target.getParentFile();
                    if (parent != null && !parent.mkdirs() && !parent.isDirectory()) {
                        throw new IOException("Could not create asset folder");
                    }
                    if (target.getName().toLowerCase(java.util.Locale.ROOT).endsWith(".obone") ||
                        target.getName().toLowerCase(java.util.Locale.ROOT).endsWith(".obonb")) {
                        if (document != null) throw new IOException("Project ZIP must contain exactly one .obone or .obonb document");
                        document = target;
                    }
                    long fileBytes = 0;
                    try (java.io.FileOutputStream output = new java.io.FileOutputStream(target)) {
                        int count;
                        while ((count = zip.read(buffer)) != -1) {
                            fileBytes += count;
                            expandedBytes += count;
                            if (expandedBytes > MAX_PROJECT_BYTES) throw new IOException("Project ZIP expands beyond 100 MB");
                            if (target.equals(document) && fileBytes > MAX_DOCUMENT_BYTES) {
                                throw new IOException("OpenBone document exceeds the 5 MB limit");
                            }
                            if (!target.equals(document) && fileBytes > MAX_ASSET_BYTES) {
                                throw new IOException("A project asset exceeds the 20 MB limit");
                            }
                            output.write(buffer, 0, count);
                        }
                    }
                }
                zip.closeEntry();
            }
        }
        if (document == null || !document.isFile()) {
            throw new IOException("Project ZIP must contain one .obone or .obonb document");
        }
        return document;
    }

    private static Bitmap decodeEmbeddedImage(String src) {
        if (src == null || !src.startsWith("data:") || src.length() > 7_000_000) return null;
        int comma = src.indexOf(',');
        if (comma < 0 || !src.substring(0, comma).endsWith(";base64")) return null;
        try {
            byte[] bytes = Base64.decode(src.substring(comma + 1), Base64.DEFAULT);
            if (bytes.length == 0 || bytes.length > MAX_ASSET_BYTES) return null;
            BitmapFactory.Options bounds = new BitmapFactory.Options();
            bounds.inJustDecodeBounds = true;
            BitmapFactory.decodeByteArray(bytes, 0, bytes.length, bounds);
            if (bounds.outWidth <= 0 || bounds.outHeight <= 0 ||
                (long) bounds.outWidth * bounds.outHeight > MAX_IMAGE_PIXELS) return null;
            BitmapFactory.Options options = new BitmapFactory.Options();
            options.inPreferredConfig = Bitmap.Config.ARGB_8888;
            return BitmapFactory.decodeByteArray(bytes, 0, bytes.length, options);
        } catch (IllegalArgumentException ex) {
            return null;
        }
    }

    private static byte[] readLimited(InputStream input, long maxBytes) throws IOException {
        try (ByteArrayOutputStream output = new ByteArrayOutputStream()) {
            byte[] buffer = new byte[8192];
            long total = 0;
            int count;
            while ((count = input.read(buffer)) != -1) {
                total += count;
                if (total > maxBytes) throw new IOException("File exceeds configured size limit");
                output.write(buffer, 0, count);
            }
            return output.toByteArray();
        }
    }

    private static byte[] readLimited(File file, long maxBytes) throws IOException {
        try (InputStream input = new FileInputStream(file);
             ByteArrayOutputStream output = new ByteArrayOutputStream()) {
            byte[] buffer = new byte[8192];
            long total = 0;
            int count;
            while ((count = input.read(buffer)) != -1) {
                total += count;
                if (total > maxBytes) throw new IOException("File exceeds configured size limit");
                output.write(buffer, 0, count);
            }
            return output.toByteArray();
        }
    }

    private static boolean isInside(File root, File candidate) throws IOException {
        String rootPath = root.getCanonicalPath();
        String candidatePath = candidate.getCanonicalPath();
        return candidatePath.startsWith(rootPath + File.separator);
    }

    private static File resolveChild(File directory, String relative) {
        if (relative == null || relative.trim().isEmpty() || relative.startsWith("/") ||
            relative.contains("\\") || relative.matches("^[A-Za-z]:.*")) return null;
        try {
            File root = directory.getCanonicalFile();
            File candidate = new File(root, relative).getCanonicalFile();
            return isInside(root, candidate) ? candidate : null;
        } catch (IOException ex) {
            return null;
        }
    }
}
