-- BGT Chat Application Database Schema
-- Supabase PostgreSQL

CREATE TABLE IF NOT EXISTS rooms (
    id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
    code VARCHAR(50) UNIQUE NOT NULL,
    name VARCHAR(100),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS users_profile (
    id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
    username VARCHAR(50) UNIQUE NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS messages (
    id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
    room_code VARCHAR(50) NOT NULL,
    username VARCHAR(50) NOT NULL,
    message_text TEXT NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Index for fast room message queries
CREATE INDEX IF NOT EXISTS idx_messages_room_code ON messages(room_code);
CREATE INDEX IF NOT EXISTS idx_messages_created_at ON messages(created_at);

-- Pre-insert BGT2026 room
INSERT INTO rooms (code, name)
VALUES ('BGT2026', 'BGT Classroom 2026')
ON CONFLICT (code) DO NOTHING;
