rootProject.name = "rest"

dependencyResolutionManagement {
    repositories {
        mavenCentral()
    }
}


include(":decksterlib")
project(":decksterlib").projectDir = file("../android/decksterlib")