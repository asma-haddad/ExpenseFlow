importScripts(
    "https://www.gstatic.com/firebasejs/12.19.0/firebase-app-compat.js"
);

importScripts(
    "https://www.gstatic.com/firebasejs/12.19.0/firebase-messaging-compat.js"
);

firebase.initializeApp({
    apiKey: "AIzaSyCqS6LM_IGn17UbRi2Gq2ImtTScMijtj-Q",
    authDomain: "expenseflowtraining.firebaseapp.com",
    projectId: "expenseflowtraining",
    storageBucket: "expenseflowtraining.firebasestorage.app",
    messagingSenderId: "286028909955",
    appId: "1:286028909955:web:4524e642f247c177df7ab6"
});

const messaging = firebase.messaging();

messaging.onBackgroundMessage((payload) => {

    console.log(
        "Background message received:",
        payload
    );

    const title =
        payload.notification?.title ?? "ExpenseFlow";

    const options = {
        body: payload.notification?.body ?? ""
    };

    self.registration.showNotification(
        title,
        options
    );
});