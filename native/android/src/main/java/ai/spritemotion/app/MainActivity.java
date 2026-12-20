package ai.spritemotion.app;

import android.os.Bundle;
import com.getcapacitor.BridgeActivity;

public class MainActivity extends BridgeActivity {
    @Override
    public void onCreate(Bundle savedInstanceState) {
        registerPlugin(OpenBonePlugin.class);
        super.onCreate(savedInstanceState);
    }
}
