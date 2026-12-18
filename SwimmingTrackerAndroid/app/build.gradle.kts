plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "com.example.yolopose"
    compileSdk = 34

    defaultConfig {
        applicationId = "com.example.yolopose"
        minSdk = 26
        targetSdk = 34
        versionCode = 1
        versionName = "1.0"

        val wifi = rootProject.file("../ESP32CameraFirmware/wifi_private.h")
            .readText().trim().substringAfter('"').substringBefore('"')
        require(wifi.matches(Regex("[A-Za-z0-9_-]{12,32}"))) { "Check wifi_private.h" }
        buildConfigField("String", "DEVICE_WIFI_PASSWORD", "\"$wifi\"")
        val endpoint = providers.gradleProperty("swimApi").orElse("https://43.133.229.47/").get()
        require(endpoint.matches(Regex("https://[a-zA-Z0-9.-]+(:[0-9]+)?/")) ||
            endpoint.matches(Regex("http://127[.]0[.]0[.]1(:[0-9]+)?/")))
        buildConfigField("String", "API_BASE_URL", "\"$endpoint\"")
        buildConfigField("String", "API_DEMO_ACCOUNT", "\"\"")
        buildConfigField("String", "API_DEMO_PASSWORD", "\"\"")

        testInstrumentationRunner = "androidx.test.runner.AndroidJUnitRunner"
    }

    buildTypes {
        release {
            isMinifyEnabled = false
            proguardFiles(
                getDefaultProguardFile("proguard-android-optimize.txt"),
                "proguard-rules.pro"
            )
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    kotlinOptions {
        jvmTarget = "17"
    }

    buildFeatures {
        buildConfig = true
        viewBinding = true
    }

    androidResources {
        noCompress += "tflite"
        ignoreAssetsPattern = "!.svn:!.git:!.ds_store:!*.scc:.*:CVS:thumbs.db:picasa.ini:*~:yolo_pose.tflite:testpic.png:README.md:map:*.tflite"
    }

    packaging {
        resources {
            excludes += "/META-INF/{AL2.0,LGPL2.1}"
        }
    }
}

dependencies {
    implementation("androidx.core:core-ktx:1.13.1")
    implementation("androidx.appcompat:appcompat:1.7.0")
    implementation("com.google.android.material:material:1.12.0")
    implementation("androidx.constraintlayout:constraintlayout:2.1.4")
    implementation("androidx.lifecycle:lifecycle-runtime-ktx:2.8.3")
    implementation("androidx.camera:camera-camera2:1.3.4")
    implementation("androidx.camera:camera-lifecycle:1.3.4")
    implementation("androidx.camera:camera-view:1.3.4")
    implementation("androidx.camera:camera-video:1.3.4")

    implementation("org.tensorflow:tensorflow-lite:2.14.0")
    implementation("org.tensorflow:tensorflow-lite-gpu-api:2.14.0")
}
