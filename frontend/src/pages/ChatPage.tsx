import { useState, useEffect } from "react";
import { useAuth } from "../hooks/useAuth";
import { useMessages } from "../hooks/useMessages";
import { useRooms } from "../hooks/useRooms";
import { MessageList } from "../components/MessageList";
import { MessageInput } from "../components/MessageInput";
import RoomSelector from "../components/RoomSelector";

const ChatPage = () => {
  const { userName, logout } = useAuth();
  const { rooms } = useRooms();
  const [selectedRoomId, setSelectedRoomId] = useState<string | null>(null);
  const { messages, isLoading, sendMessage, isSending } =
    useMessages(selectedRoomId);

  useEffect(() => {
    if (rooms.length > 0 && !selectedRoomId) {
      setSelectedRoomId(rooms[0].id);
    }
  }, [rooms, selectedRoomId]);

  const handleSendMessage = (content: string) => {
    if (selectedRoomId) {
      sendMessage({ content, roomId: selectedRoomId });
    }
  };

  return (
    <div className="h-screen flex flex-col bg-gray-50">
      <header className="bg-white border-b shadow-sm">
        <div className="px-4 py-3 flex justify-between items-center">
          <h1 className="text-xl font-bold text-gray-900">ChatApp</h1>
          <div className="flex items-center gap-4">
            <span className="text-sm text-gray-600">Welcome, {userName}</span>
            <button
              onClick={logout}
              className="px-4 py-2 text-sm text-red-600 hover:text-red-700"
            >
              Logout
            </button>
          </div>
        </div>
      </header>

      <div className="flex-1 flex overflow-hidden">
        <RoomSelector
          selectedRoomId={selectedRoomId}
          onRoomSelect={setSelectedRoomId}
        />
        <div className="flex-1 flex flex-col bg-white">
          {selectedRoomId ? (
            <>
              {isLoading ? (
                <div className="flex-1 flex items-center justify-center">
                  <div className="text-gray-500">Loading messages...</div>
                </div>
              ) : (
                <MessageList messages={messages} />
              )}
              <MessageInput onSend={handleSendMessage} isSending={isSending} />
            </>
          ) : (
            <div className="flex-1 flex items-center justify-center">
              <div className="text-center text-gray-500">
                <p className="text-lg mb-2">Select a room to start chatting</p>
                <p className="text-sm">Or create a new room to get started!</p>
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};

export default ChatPage;
