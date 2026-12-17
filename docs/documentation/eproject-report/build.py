# Builds report.html from report_body.html: fills in the database tables (from the EF model snapshot
# columns, cols.json) and the task sheet. Run: py build.py <cols.json>
import json, sys, html, pathlib

HERE = pathlib.Path(__file__).parent
cols = json.load(open(sys.argv[1], encoding="utf-8"))

# Table purpose, in the order the tables are presented
TABLES = [
    ("account", "Login account and common personal details of every user (one role per account)."),
    ("staff_profile", "Work details of an ADMIN, STAFF or TEACHER account (1–1 with account)."),
    ("student_profile", "Admission details of a STUDENT account (1–1 with account)."),
    ("competition", "A painting competition; its status follows the dates."),
    ("competition_milestone", "Dates of the competition timeline (announced, grading, results) and custom milestones."),
    ("competition_award", "Awards planned for a competition (rank, prize value, number of winners)."),
    ("competition_judge", "Teachers on the jury of a competition; exactly one is the chair."),
    ("grading_criterion", "Library of grading criteria kept by the Admin."),
    ("competition_criterion", "Criteria used by one competition with their weights (total 100%)."),
    ("rating_threshold", "Minimum average score of each rating (BEST, BETTER, GOOD, MODERATE)."),
    ("submission", "A student's entry to a competition: title, poem/quotation/story, description."),
    ("submission_image", "The 1–5 pictures of an entry, stored on disk by File I/O."),
    ("judge_evaluation", "The grading of one entry by one judge."),
    ("judge_score", "The score of one criterion inside a judge's grading."),
    ("evaluation", "Final result of an entry once the whole jury has graded it."),
    ("award_issued", "An award given to an entry when the results are published."),
    ("exhibition", "An exhibition held in the country."),
    ("exhibition_entry", "A painting sent to an exhibition, its price, sale and payment to the student."),
    ("exhibition_invitation", "Invitation from the staff asking a student to show a painting."),
    ("customer", "Buyer of a painting (no login)."),
    ("notification", "In-app notification (bell) of an account."),
    ("device_token", "Phone registered for push notifications (optional Firebase)."),
    ("password_reset_token", "One-time token for the forgot-password e-mail (only a hash is stored)."),
    ("audit_log", "Activity log: who did what, when, on which object."),
]

# Short description of the columns that are not obvious from their name
DESC = {
    "account.username": "Login name, unique", "account.password_hash": "BCrypt hash of the password",
    "account.email": "Unique", "account.gender": "M, F or O", "account.role": "ADMIN, STAFF, TEACHER, STUDENT",
    "account.active": "0 = locked, cannot sign in", "account.security_stamp": "Changed on password change or lock; signs out old sessions",
    "staff_profile.account_id": "FK account, unique", "staff_profile.staff_code": "Unique staff code",
    "staff_profile.classes_in_charge": "Classes handled", "staff_profile.subjects_in_charge": "Subjects handled",
    "student_profile.account_id": "FK account, unique", "student_profile.student_code": "Unique student code (HV0001…)",
    "student_profile.enrollment_status": "STUDYING, GRADUATED, SUSPENDED, DROPPED",
    "competition.code": "Generated unique code", "competition.description": "Rich text (sanitised)",
    "competition.rules": "Conditions of the competition (rich text)", "competition.start_date": "Submissions open",
    "competition.end_date": "Submissions close at 23:59:59 of this day", "competition.status": "UPCOMING, ONGOING, CLOSED, GRADED",
    "competition.created_by": "FK staff_profile", "competition.published_by": "FK staff_profile who published the results",
    "competition.published_at": "When the results were published", "competition.result_remarks": "Remarks on the competition results",
    "competition.cover_image_path": "Cover picture (relative path)",
    "competition_milestone.type": "ANNOUNCED, GRADING_START, GRADING_END, RESULTS or OTHER (custom)",
    "competition_milestone.sort_order": "Order of milestones on the same day",
    "competition_award.rank_no": "1 = first prize", "competition_award.prize_value": "USD, ≥ 0", "competition_award.quantity": "Number of winners, ≥ 1",
    "competition_judge.judge_id": "FK staff_profile (TEACHER)", "competition_judge.is_chair": "Chair of the jury",
    "grading_criterion.active": "Hidden from new competitions when 0",
    "competition_criterion.criterion_id": "FK grading_criterion", "competition_criterion.weight_percent": "0 < weight ≤ 100; total 100",
    "rating_threshold.rating": "BEST, BETTER, GOOD, MODERATE", "rating_threshold.min_score": "0–100; below MODERATE = NORMAL",
    "submission.student_id": "FK student_profile; unique with competition_id (1 entry per competition)",
    "submission.text_type": "POEM, QUOTATION, STORY, OTHER", "submission.text_content": "The poem, quotation or story",
    "submission.description": "Why the student made it", "submission.image_path": "Cover picture (copy of the cover image row)",
    "submission.thumbnail_path": "Cover thumbnail", "submission.file_size": "Bytes, > 0",
    "submission.disqualified_at": "Set when disqualified after publishing", "submission.disqualified_reason": "Reason given by staff/admin",
    "submission.exhibition_offer": "NONE, DISPLAY, SALE: what the institute may do without asking (BR-55)",
    "submission.offer_price": "Price when the offer is SALE",
    "submission_image.image_path": "uploads/submissions/{competitionId}/{guid}.{ext}", "submission_image.content_type": "image/jpeg, image/png, image/webp",
    "submission_image.is_cover": "Picture shown in lists", "submission_image.thumbnail_path": "Small JPEG made with SkiaSharp",
    "judge_evaluation.judge_id": "FK staff_profile; unique with submission_id", "judge_evaluation.total_score": "Σ score × weight / 100, 0–100",
    "judge_evaluation.disqualified": "Judge disqualified the entry (reason required)",
    "judge_evaluation.positive_points": "Remarks", "judge_evaluation.negative_points": "Remarks / disqualify reason",
    "judge_evaluation.improvement_areas": "Remarks",
    "judge_score.judge_evaluation_id": "FK judge_evaluation", "judge_score.competition_criterion_id": "FK competition_criterion",
    "judge_score.score": "0–100",
    "evaluation.submission_id": "FK submission, unique", "evaluation.total_score": "Average of the jury",
    "evaluation.rating": "BEST, BETTER, GOOD, MODERATE, NORMAL, DISQUALIFIED", "evaluation.evaluated_by": "FK staff_profile (chair of the jury)",
    "award_issued.competition_award_id": "FK competition_award", "award_issued.submission_id": "FK submission, unique (1 award per student)",
    "award_issued.issued_by": "FK staff_profile",
    "exhibition.status": "UPCOMING, ONGOING, FINISHED, CANCELLED", "exhibition.cancel_reason": "Required when cancelled",
    "exhibition.created_by": "FK staff_profile",
    "exhibition_entry.asking_price": "Price set by the student; NULL = shown only, not for sale",
    "exhibition_entry.status": "PENDING, ACCEPTED, REJECTED, SOLD, UNSOLD, WITHDRAWN",
    "exhibition_entry.proposed_by": "FK account that proposed it", "exhibition_entry.reviewed_by": "FK staff_profile that accepted/rejected",
    "exhibition_entry.reject_reason": "Required for REJECTED / WITHDRAWN", "exhibition_entry.sold_price": "Required when SOLD",
    "exhibition_entry.sold_date": "Inside the exhibition dates", "exhibition_entry.customer_id": "FK customer, required when SOLD",
    "exhibition_entry.paid_to_student": "Money handed to the student", "exhibition_entry.paid_amount": "Equals sold_price",
    "exhibition_entry.paid_date": "≥ sold_date",
    "exhibition_invitation.status": "PENDING, ACCEPTED, DECLINED, WITHDRAWN, EXPIRED", "exhibition_invitation.respond_by": "Answer deadline",
    "exhibition_invitation.invited_by": "FK staff_profile", "exhibition_invitation.entry_id": "FK exhibition_entry created on accept",
    "notification.link": "Page opened from the notification", "device_token.platform": "android / ios",
    "password_reset_token.token_hash": "SHA-256 of the token sent by e-mail", "password_reset_token.used_at": "Token can be used once",
    "audit_log.category": "LOGIN, ACCOUNT, COMPETITION, SUBMISSION, GRADING, AWARD, EXHIBITION, SALE, OTHER",
    "audit_log.entity": "Object type", "audit_log.entity_id": "Object id",
}
FK_NAMES = {"created_by", "published_by", "evaluated_by", "issued_by", "proposed_by", "reviewed_by", "invited_by", "judge_id"}
SKIP = {"created_at", "updated_at"}
TAIL = ["row_version"]


def sql_type(t):
    return t.replace("datetime2(0)", "datetime2").upper().replace("NVARCHAR(MAX)", "NVARCHAR(MAX)")


def table_html(name, purpose, no):
    rows = [c for c in cols[name] if c["col"] not in SKIP]
    rows.sort(key=lambda c: (c["col"] != "id", c["col"] in TAIL, 0))
    out = [f'<h4>5.5.{no} {name}</h4><p>{html.escape(purpose)}</p>',
           '<table><tr><th>Column</th><th>Type</th><th>Null</th><th>Key</th><th>Description</th></tr>']
    for c in rows:
        col = c["col"]
        key = "PK" if col == "id" else ("FK" if col.endswith("_id") or col in FK_NAMES else "")
        desc = DESC.get(f"{name}.{col}", "")
        if col == "row_version":
            desc = "Detects concurrent changes"
        out.append(f'<tr><td>{col}</td><td>{html.escape(sql_type(c["sql"]))}</td><td>{"No" if c["req"] else "Yes"}</td>'
                   f'<td>{key}</td><td>{html.escape(desc)}</td></tr>')
    out.append("</table>")
    return "\n".join(out)


db = "\n".join(table_html(n, p, i + 1) for i, (n, p) in enumerate(TABLES))
assert set(cols) == {n for n, _ in TABLES}, set(cols) ^ {n for n, _ in TABLES}

body = (HERE / "report_body.html").read_text(encoding="utf-8")
tasks = (HERE / "tasks.html").read_text(encoding="utf-8")
import base64
CAPTIONS = [
    ("01_home", "Home page (guest): upcoming and ongoing competitions, entries and award winners"),
    ("02_login", "Login page"),
    ("03_student_dashboard", "Student dashboard"),
    ("04_student_submit", "Student – submit an entry (1–5 pictures and a poem, quotation or story)"),
    ("05_student_results", "Student – my results with ratings and remarks"),
    ("06_student_offers", "Student – exhibition offers (allow the staff to show or sell a painting)"),
    ("07_teacher_grading", "Teacher – grading an entry by weighted criteria"),
    ("08_staff_competition", "Staff – competition details with timeline and grading progress"),
    ("09_staff_exhibition_entries", "Staff – paintings of an exhibition with price and status"),
    ("10_staff_report", "Staff – report RPT-01: submissions of a competition by rating"),
    ("11_admin_students", "Admin – student accounts"),
]
shots = []
for i, (f, cap) in enumerate(CAPTIONS, 1):
    data = base64.b64encode((HERE / "shots" / (f + ".png")).read_bytes()).decode()
    shots.append(f'<div class="diagram"><img src="data:image/png;base64,{data}" style="width:640px"></div><p class="caption">Screen {i} – {cap}</p>')
out = (body.replace("<!--DBTABLES-->", db).replace("<!--TASKSHEET-->", tasks)
       .replace("<!--SCREENSHOTS-->", "\n".join(shots)))
(HERE / "report.html").write_text(out, encoding="utf-8")
print("ok", len(out))
