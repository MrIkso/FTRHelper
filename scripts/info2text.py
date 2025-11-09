import struct
from pathlib import Path
import argparse
import csv

def read_null_terminated_bytes(f):
    buf = bytearray()
    while True:
        b = f.read(1)
        if not b or b == b'\x00':
            break
        buf.extend(b)
    return bytes(buf)

def unpack_info_file(filepath: Path):
    if not filepath.exists():
        print(f"Error: File not found at '{filepath}'")
        return

    output_path = filepath.with_suffix(filepath.suffix + '.csv')
    file_type = "speech" if "speech" in filepath.name.lower() else "ui"
    print(f"Unpacking '{filepath.name}' -> '{output_path.name}' (Type: {file_type})")

    try:
        with open(filepath, 'rb') as f:
            count_data = f.read(4)
            if len(count_data) != 4:
                print("Error: Failed to read entries count.")
                return

            count = struct.unpack('<I', count_data)[0]
            print(f"Found {count} entries.")

            offset_entries = []
            for _ in range(count):
                if file_type == "speech":
                    offset_entry_pos = f.tell()
                    unknown_data = f.read(24)
                    if len(unknown_data) != 24:
                        raise ValueError("Unexpected EOF while reading unknown_data.")

                    id_offset_raw = f.read(4)
                    text_offset_raw = f.read(4)
                    if len(id_offset_raw) != 4 or len(text_offset_raw) != 4:
                        raise ValueError("Unexpected EOF while reading offsets.")

                    id_offset_val = struct.unpack('<I', id_offset_raw)[0]
                    text_offset_val = struct.unpack('<I', text_offset_raw)[0]

                    id_abs_pos = offset_entry_pos + 24 + id_offset_val
                    text_abs_pos = offset_entry_pos + 28 + text_offset_val

                    offset_entries.append({
                        "unknown_data": unknown_data,
                        "id_pos": id_abs_pos,
                        "text_pos": text_abs_pos
                    })
                else:  # ui
                    offset_entry_pos = f.tell()

                    id_offset_raw = f.read(4)
                    text_offset_raw = f.read(4)
                    if len(id_offset_raw) != 4 or len(text_offset_raw) != 4:
                        raise ValueError("Unexpected EOF while reading offsets.")

                    id_offset_val = struct.unpack('<I', id_offset_raw)[0]
                    text_offset_val = struct.unpack('<I', text_offset_raw)[0]

                    id_abs_pos = offset_entry_pos + id_offset_val
                    text_abs_pos = offset_entry_pos + 4 + text_offset_val

                    offset_entries.append({
                        "id_pos": id_abs_pos,
                        "text_pos": text_abs_pos
                    })

            rows = []
            for entry in offset_entries:
                f.seek(entry["id_pos"])
                id_bytes = read_null_terminated_bytes(f)
                id_str = id_bytes.decode('cp1251', errors='ignore')

                f.seek(entry["text_pos"])
                text_bytes = read_null_terminated_bytes(f)
                text_str = text_bytes.decode('cp1251', errors='ignore')

                if file_type == "speech":
                    meta = entry["unknown_data"]
                    meta1 = meta[:12].rstrip(b'\x00').hex()
                    meta2 = meta[12:].rstrip(b'\x00').hex()
                    rows.append([meta1, meta2, id_str, text_str])
                else:
                    rows.append([id_str, text_str])

        with open(output_path, 'w', encoding='utf-8', newline='') as csvfile:
            writer = csv.writer(csvfile)
            if file_type == "speech":
                writer.writerow(["meta1_hex", "meta2_hex", "id", "text"])
            else:
                writer.writerow(["id", "text"])
            writer.writerows(rows)

        print(f"Unpacking complete. Output saved to '{output_path}'")

    except Exception as e:
        print(f"An error occurred during unpacking: {e}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(
        description="Extracts the uitext.info and speech.info localization files from the game Full Throttle Remastered into CSV."
    )
    parser.add_argument("filepath", help="Path to the .info file to unpack.")
    args = parser.parse_args()

    unpack_info_file(Path(args.filepath))
