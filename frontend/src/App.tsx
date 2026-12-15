import { useEffect, useState } from "react";
import "./App.css";

function App() {
  const [status, setStatus] = useState("Connecting...");
  const [serverTime, setServerTime] = useState("");

  useEffect(() => {
    fetch(`${import.meta.env.VITE_API_URL}/api/health`)
      .then((res) => {
        if (!res.ok) throw new Error("API unavailable");
        return res.json();
      })
      .then((data) => {
        setStatus("Connected");
        setServerTime(data.timestamp);
      })
      .catch(() => setStatus("Disconnected"));
  }, []);

  return (
    <main>
      <h1>ExamSphere</h1>
      <p>Online Examination & Monitoring System</p>
      <h2>System Status</h2>
      <p>Frontend: Running</p>
      <p>Backend: {status}</p>
      <p>Database: Pending</p>
      <p>Server Time: {serverTime}</p>
    </main>
  );
}

export default App;