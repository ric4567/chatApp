import { useState, FormEvent } from "react";

interface MessageInputProps {
  onSend: (content: string) => void;
  isSending: boolean;
}

export const MessageInput = ({ onSend, isSending }: MessageInputProps) => {
  const [content, setContent] = useState("");

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    if (content.trim() && !isSending) {
      onSend(content.trim());
      setContent("");
    }
  };

  return (
    <form onSubmit={handleSubmit} className="border-t p-4">
      <div className="flex gap-2">
        <input
          type="text"
          value={content}
          onChange={(e) => setContent(e.target.value)}
          placeholder="Type a message or /stock=CODE for stock quotes..."
          className="flex-1 px-4 py-2 border border-gray-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500"
          disabled={isSending}
        />
        <button
          type="submit"
          disabled={!content.trim() || isSending}
          className="px-6 py-2 bg-blue-600 text-white rounded-lg hover:bg-blue-700 disabled:opacity-50 disabled:cursor-not-allowed"
        >
          {isSending ? "Sending..." : "Send"}
        </button>
      </div>
      <p className="text-xs text-gray-500 mt-2">
        Tip: Use /stock=CODE (e.g., /stock=msft.us) to get stock quotes
      </p>
    </form>
  );
};
