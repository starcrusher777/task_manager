export const config = {
  apiUrl: process.env.NEXT_PUBLIC_API_URL || 'http://localhost:5000',
  signalRUrl: process.env.NEXT_PUBLIC_SIGNALR_URL || 'http://localhost:5000/taskhub',
};
