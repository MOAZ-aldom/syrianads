// ============================================
// SYRIAN ADS - MAIN JAVASCRIPT
// ============================================

// ===== PAGE PROGRESS BAR =====
(function () {
  var bar = document.createElement('div');
  bar.id = 'page-progress';
  bar.style.width = '0%';
  document.body.prepend(bar);

  window.addEventListener('scroll', function () {
    var scrollTop = window.scrollY;
    var docHeight = document.documentElement.scrollHeight - window.innerHeight;
    var pct = docHeight > 0 ? (scrollTop / docHeight) * 100 : 0;
    bar.style.width = pct + '%';
  });
})();

// ===== SCROLL TO TOP BUTTON =====
(function () {
  var btn = document.createElement('button');
  btn.id = 'scroll-top-btn';
  btn.innerHTML = '<i class="fas fa-chevron-up"></i>';
  btn.title = 'العودة للأعلى';
  document.body.appendChild(btn);

  window.addEventListener('scroll', function () {
    btn.classList.toggle('visible', window.scrollY > 300);
  });

  btn.addEventListener('click', function () {
    window.scrollTo({ top: 0, behavior: 'smooth' });
  });
})();

// إرسال CSRF token تلقائياً مع كل jQuery AJAX POST
$(function () {
  var token = $('meta[name="csrf-token"]').attr('content');
  if (token) {
    $.ajaxSetup({
      beforeSend: function (xhr, settings) {
        if (settings.type === 'POST') {
          xhr.setRequestHeader('RequestVerificationToken', token);
        }
      }
    });
  }
});

$(document).ready(function () {

  // Auto-hide flash messages
  setTimeout(function () {
    $('.alert-flash').fadeOut(600);
  }, 4000);

  // Image Gallery - Thumbnails
  $(document).on('click', '.thumb-list img', function () {
    var src = $(this).attr('src');
    $('.main-image img').attr('src', src);
    $('.thumb-list img').removeClass('active');
    $(this).addClass('active');
  });

  // Like Button (Ad Detail)
  $(document).on('click', '#like-btn', function () {
    var adId = $(this).data('ad-id');
    var btn = $(this);

    $.post('/Ads/Like/' + adId, function (res) {
      if (res.liked) {
        btn.addClass('liked');
        btn.html('<i class="fas fa-heart"></i> أعجبني (' + res.count + ')');
      } else {
        btn.removeClass('liked');
        btn.html('<i class="far fa-heart"></i> أعجبني (' + res.count + ')');
      }
      $('.like-count').text(res.count);
      $('.like-pct-value').text(res.percentage + '%');
      $('.like-progress-bar').css('width', Math.min(res.percentage, 100) + '%');
    });
  });

  // Image upload preview
  $(document).on('change', '#ad-images', function () {
    var files = this.files;
    $('#image-preview').empty();
    for (var i = 0; i < Math.min(files.length, 5); i++) {
      var reader = new FileReader();
      reader.onload = function (e) {
        $('#image-preview').append('<img src="' + e.target.result + '">');
      };
      reader.readAsDataURL(files[i]);
    }
  });

  // Drag and drop upload area
  $('.image-upload-area').on('click', function () {
    $('#ad-images').trigger('click');
  });

  // Dynamic attributes
  var attrCount = 0;
  $(document).on('click', '#add-attr-btn', function () {
    attrCount++;
    var html = '<div class="attr-row form-row" id="attr-' + attrCount + '">' +
      '<div class="form-group">' +
      '<input type="text" name="AttributeKeys[]" class="form-control" placeholder="مثال: الموديل">' +
      '</div>' +
      '<div class="form-group">' +
      '<input type="text" name="AttributeValues[]" class="form-control" placeholder="القيمة">' +
      '</div>' +
      '<button type="button" class="btn-sm btn-danger remove-attr-btn" data-id="' + attrCount + '">' +
      '<i class="fas fa-times"></i></button>' +
      '</div>';
    $('#attrs-container').append(html);
  });

  $(document).on('click', '.remove-attr-btn', function () {
    var id = $(this).data('id');
    $('#attr-' + id).remove();
  });

  // Card number formatting (mock payment)
  $(document).on('input', '#card-number', function () {
    var val = $(this).val().replace(/\D/g, '').substring(0, 16);
    var formatted = val.match(/.{1,4}/g);
    $(this).val(formatted ? formatted.join(' ') : val);
  });

  // Expiry date auto-format MM/YY
  $(document).on('input', '#expiry-date', function () {
    var val = $(this).val().replace(/\D/g, '').substring(0, 4);
    if (val.length >= 3) val = val.substring(0, 2) + '/' + val.substring(2);
    $(this).val(val);
  });

  // Show phone number on click
  $(document).on('click', '#show-phone-btn', function () {
    var phone = $(this).data('phone');
    $(this).html('<i class="fas fa-phone"></i> ' + phone);
    $(this).css({ background: 'var(--success)', color: 'white', cursor: 'default' });
    $(this).off('click');
  });

  // Sort change auto submit
  $(document).on('change', '#sort-select', function () {
    $(this).closest('form').submit();
  });

  // Confirm delete
  $(document).on('click', '.confirm-delete', function (e) {
    if (!confirm('هل أنت متأكد من حذف هذا الإعلان؟')) {
      e.preventDefault();
    }
  });

  // Admin: reject modal (قائمة أسباب جاهزة + خيار إدخال سبب مخصص)
  var currentRejectAdId = null;

  $(document).on('click', '.reject-btn', function () {
    currentRejectAdId = $(this).data('id');
    $('#rejectReasonSelect').prop('selectedIndex', 0);
    $('#rejectReasonCustom').hide().val('');
    $('#rejectModal').addClass('open');
  });

  $(document).on('change', '#rejectReasonSelect', function () {
    if ($(this).val() === 'other') {
      $('#rejectReasonCustom').show().focus();
    } else {
      $('#rejectReasonCustom').hide();
    }
  });

  $(document).on('click', '#cancelRejectBtn', function () {
    $('#rejectModal').removeClass('open');
    currentRejectAdId = null;
  });

  $(document).on('click', '#confirmRejectBtn', function () {
    var selected = $('#rejectReasonSelect').val();
    var reason = selected === 'other' ? $('#rejectReasonCustom').val().trim() : selected;

    if (!reason) {
      alert('يرجى كتابة سبب الرفض');
      return;
    }
    if (!currentRejectAdId) return;

    var token = $('[name=__RequestVerificationToken]').val();
    $('<form method="post" action="/Admin/RejectAd/' + currentRejectAdId + '">' +
      '<input type="hidden" name="reason" value="' + reason.replace(/"/g, '&quot;') + '">' +
      '<input type="hidden" name="__RequestVerificationToken" value="' + token + '">' +
      '</form>').appendTo('body').submit();
  });

  // إغلاق نافذة الرفض عند الضغط على الخلفية
  $(document).on('click', '#rejectModal', function (e) {
    if (e.target.id === 'rejectModal') {
      $('#rejectModal').removeClass('open');
      currentRejectAdId = null;
    }
  });

});

// ===== User Dropdown Menu =====
function toggleUserMenu() {
    var d = document.getElementById('userDropdown');
    if (d) d.classList.toggle('open');
}

// إغلاق القائمة عند الضغط خارجها
document.addEventListener('click', function(e) {
    var menu = document.querySelector('.user-menu');
    if (menu && !menu.contains(e.target)) {
        var d = document.getElementById('userDropdown');
        if (d) d.classList.remove('open');
    }
});

// ===== ANIMATED NUMBER COUNTERS =====
function animateCounter(el, target, duration) {
    var start = 0;
    var increment = target / (duration / 16);
    var timer = setInterval(function () {
        start += increment;
        if (start >= target) {
            el.textContent = target.toLocaleString('ar');
            clearInterval(timer);
        } else {
            el.textContent = Math.floor(start).toLocaleString('ar');
        }
    }, 16);
}

document.addEventListener('DOMContentLoaded', function () {
    var counters = document.querySelectorAll('.hero-stat strong');
    if (counters.length === 0) return;

    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (entry.isIntersecting) {
                var el = entry.target;
                var raw = el.textContent.replace(/[^\d]/g, '');
                var target = parseInt(raw, 10);
                if (!isNaN(target) && target > 0) {
                    animateCounter(el, target, 1200);
                }
                observer.unobserve(el);
            }
        });
    }, { threshold: 0.5 });

    counters.forEach(function (c) { observer.observe(c); });
});

// ===== RIPPLE EFFECT ON BUTTONS =====
document.addEventListener('click', function (e) {
    var btn = e.target.closest('.btn-primary-full');
    if (!btn) return;
    var rect = btn.getBoundingClientRect();
    var ripple = document.createElement('span');
    ripple.classList.add('ripple');
    var size = Math.max(rect.width, rect.height);
    ripple.style.width = ripple.style.height = size + 'px';
    ripple.style.left = (e.clientX - rect.left - size / 2) + 'px';
    ripple.style.top = (e.clientY - rect.top - size / 2) + 'px';
    btn.appendChild(ripple);
    setTimeout(function () { ripple.remove(); }, 600);
});

// ===== CARD ENTRANCE VIA INTERSECTION OBSERVER =====
document.addEventListener('DOMContentLoaded', function () {
    var cards = document.querySelectorAll('.ad-card, .category-card, .stat-card, .my-ads-card');
    var io = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (entry.isIntersecting) {
                entry.target.style.opacity = '1';
                io.unobserve(entry.target);
            }
        });
    }, { threshold: 0.1 });
    cards.forEach(function (card) {
        io.observe(card);
    });
});
