# Epiphany cho Brann và Lyra — thiết kế ngắn

## Mục đích
Hiện chỉ 4 lá của Kael có biến thể Epiphany. Epiphany khi hồi phục INSANE, ô Epiphany ở Rest và Memory Smith
không làm gì với Brann/Lyra. Thêm 3 biến thể cho mỗi lá gốc của Brann (4 lá) và Lyra (5 lá) = 27 biến thể,
mỗi người có bản sắc riêng như Combo của Kael.

- Brann (Guardian): Block biến thành sát thương, khống chế bằng Weak.
- Lyra (Mage): quản lý Sanity, động cơ năng lượng/rút bài, nối Combo với đội.

Non-goals: không thêm lá gốc mới, không đổi cơ chế Epiphany (5%/lá, chọn 1/3, không bừng tỉnh lại), không cân bằng lại Kael.

## Approaches
- **A. Chỉ hiệu ứng có sẵn** — chỉ thêm dữ liệu. Bị loại: biến thể thành "+số" hoặc mượn Combo của Kael.
- **B. Thêm 3 hiệu ứng mới** — người dùng chọn B.

## Hiệu ứng mới (CardData + PlayCard + Describe)
| Field | Ý nghĩa |
|---|---|
| `weak` (int) | Gây Weak N lên mục tiêu; `hitAll` thì lên mọi quái còn sống. Dùng `Enemy.ApplyWeak` có sẵn. |
| `blockDamage` (bool) | Sát thương mỗi đòn = Block chung hiện có (+Strength +vũ khí như mọi đòn khác). |
| `sanityTop` (int) | Giảm Sanity của người có Sanity cao nhất (hoà → người đứng trước). Về 0 khi INSANE vẫn hồi phục như thường. |

Mô tả lá: Body Slam hiện số sát thương thật trong trận (truyền Block chung vào `Describe`), ngoài trận ghi luật.

## Biến thể (số liệu là bản đầu, cân như các biến thể của Kael)
**Brann**
| Gốc | Biến thể 1 | Biến thể 2 | Biến thể 3 |
|---|---|---|---|
| Guard (1): 5 Block | Bulwark (1): 8 Block | Deterrent (1, chọn mục tiêu): 4 Block, Weak 1 | Steady Guard (1): 4 Block, rút 1 |
| Shield Bash (1): 4 dmg, 4 Block | Body Slam (1): dmg = Block | Crushing Bash (1): 4 dmg, 3 Block, Weak 1 | Rallying Bash (1): 4 dmg, 4 Block, +1 Combo |
| Sweep (1): 4 dmg ALL | Crippling Sweep (1): 4 dmg ALL, Weak 1 ALL | Wide Sweep (1): 3 dmg ×2 ALL | Guarded Sweep (1): 4 dmg ALL, 4 Block |
| Fortify (2): 12 Block | Iron Fortress (2): 16 Block | Entrench (2): 12 Block, Retain | Counterweight (2): 9 Block, Weak 1 ALL |

**Lyra**
| Gốc | Biến thể 1 | Biến thể 2 | Biến thể 3 |
|---|---|---|---|
| Spark (1): 4 dmg | Arc (1): 3 dmg ×2 | Chain Spark (1): 3 dmg ALL | Mind Spark (1): 4 dmg, cả đội −5 Sanity |
| Quick Study (0): rút 2 | Deep Study (1): rút 3 | Recall (0): rút 2; Combo 2+: +1 Energy | Calm Study (0): rút 1, cả đội −6 Sanity |
| Focus Mind (1): cả đội −15 Sanity | Soothe (1): người căng nhất −30 Sanity | Steady Mind (1): cả đội −12 Sanity, Retain | Breathe (0): cả đội −8 Sanity |
| Mana Surge (0): +1 Energy | Focused Surge (0): +1 Energy, Retain | Mana Burst (0, Power): +2 Energy (1 lần/trận) | Mana Flow (0): +1 Energy; Combo 1+: rút 1 |
| Mend (1): hồi 5 | Renew (1): hồi 4, cả đội −8 Sanity | Greater Mend (2): hồi 11 | Quick Mend (0): hồi 3 |

## Test
- Sửa `CardEpiphanyTests`: mọi lá khởi đầu của cả 3 nhân vật có đúng 3 biến thể, biến thể không bừng tỉnh lại
  (bỏ assert "Guard không có biến thể").
- Thêm test cho sát thương Body Slam theo Block.

## Để người làm tự quyết
Tên hằng/thứ tự field, vị trí dòng mô tả trên lá.
